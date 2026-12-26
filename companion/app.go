// The host supplies only pointer events, in screen-local logical units.
// All animation, settings, drawing and menu actions run on the UI thread.
package main

import (
	"encoding/json"
	"fmt"
	"image"
	"os"
	"path/filepath"
	"strconv"
	"strings"
	"time"
)

type Input struct {
	X, Y                           int
	Screen                         image.Rectangle
	Scale                          float64
	Buttons, Press, Release, Wheel int
}

type Frame struct {
	X, Y, Side         int
	Pixels             *image.RGBA // top down, premultiplied, immutable. nil when hidden
	ShowSettings, Quit bool
	Sound              string
}

type Item struct {
	ID, Label string
	Checked   bool
	Children  []Item
}

var (
	names     = []string{"百变怪", "皮卡丘", "妙蛙种子", "小火龙", "杰尼龟", "伊布", "胖丁", "耿鬼", "卡比兽", "月亮伊布"}
	sizes     = []int{26, 36, 48, 64}
	speeds    = []float64{13, 21, 37}
	opacities = []float64{1, .8, .6}
)

type options struct {
	Form, Style, Size, Opacity, Speed int
	Double, Sound                     bool
}

func defaults() options { return options{Size: 1, Speed: 1, Double: true} }
func (o options) valid() bool {
	return o.Form >= 0 && o.Form < len(names) && o.Style >= 0 && o.Style < 3 &&
		o.Size >= 0 && o.Size < len(sizes) && o.Speed >= 0 && o.Speed < len(speeds) &&
		o.Opacity >= 0 && o.Opacity < len(opacities)
}

type App struct {
	opt                options
	settings, assets   string
	start              time.Time
	paused, quit, show bool
	pendingSound       string
	motion             motion
	art                renderer
	// Host-independent notifications from an explicit second launch.
	poll   func() string
	pollAt int64
}

func newApp(assets, settings string) *App {
	a := &App{opt: defaults(), settings: settings, assets: assets, start: time.Now()}
	if b, err := os.ReadFile(settings); err == nil {
		o := defaults()
		if json.Unmarshal(b, &o) == nil && o.valid() {
			a.opt = o
		}
	}
	a.art.root = assets
	return a
}
func (a *App) save() {
	if a.settings == "" {
		return
	}
	b, _ := json.Marshal(a.opt)
	if err := writeFile(a.settings, b); err != nil {
		fmt.Fprintln(os.Stderr, "Ditto Cursor: saving options:", err)
	}
}

func writeFile(path string, b []byte) error {
	f, err := os.CreateTemp(filepath.Dir(path), ".ditto-*")
	if err != nil {
		return err
	}
	defer os.Remove(f.Name())
	_, err = f.Write(b)
	if closeErr := f.Close(); err == nil {
		err = closeErr
	}
	if err != nil {
		return err
	}
	return os.Rename(f.Name(), path)
}

func choices(id, label string, labels []string, current int) Item {
	group := Item{ID: id, Label: label}
	for i, s := range labels {
		group.Children = append(group.Children, Item{ID: id + ":" + strconv.Itoa(i), Label: s, Checked: i == current})
	}
	return group
}
func (a *App) Menu() []Item {
	o := a.opt
	return []Item{
		{ID: "random", Label: "随机变身"}, {ID: "reset", Label: "变回原形"}, {},
		choices("form", "选择形态", names, o.Form),
		choices("style", "画风", []string{"贴纸", "立体", "像素"}, o.Style),
		choices("size", "大小", []string{"26 px", "36 px", "48 px", "64 px"}, o.Size),
		choices("opacity", "不透明度", []string{"100%", "80%", "60%"}, o.Opacity),
		choices("speed", "跟随速度", []string{"悠闲", "标准", "灵敏"}, o.Speed), {},
		{ID: "double", Label: "双击变身", Checked: o.Double},
		{ID: "sound", Label: "动作音效", Checked: o.Sound},
		{ID: "pause", Label: "暂停跟随", Checked: a.paused},
		{ID: "quit", Label: "退出 Ditto Cursor"},
	}
}

func (a *App) millis() int64 { return time.Since(a.start).Milliseconds() }
func (a *App) Command(id string) {
	cmd, s, hasArg := strings.Cut(id, ":")
	n, err := strconv.Atoi(s)
	if hasArg && (err != nil || n < 0) {
		return
	}
	before := a.opt
	switch cmd {
	case "quit":
		a.quit = true
		return
	case "settings":
		a.show = true
		return
	case "pause":
		a.paused = !a.paused
		a.motion = motion{}
		a.pendingSound = ""
		return
	case "double":
		a.opt.Double = !a.opt.Double
	case "sound":
		a.opt.Sound = !a.opt.Sound
	case "random", "reset", "form":
		if cmd == "form" && (!hasArg || n >= len(names)) {
			return
		}
		if cmd == "random" {
			n = -1
		}
		if cmd == "reset" {
			n = 0
		}
		a.choose(n, a.millis())
	case "size", "style", "opacity", "speed":
		if !hasArg {
			return
		}
		switch cmd {
		case "size":
			a.opt.Size = n
		case "style":
			a.opt.Style = n
		case "opacity":
			a.opt.Opacity = n
		case "speed":
			a.opt.Speed = n
		}
		if !a.opt.valid() {
			a.opt = before
			return
		}
	default:
		return
	}
	if a.opt != before {
		a.save()
	}
}

func (a *App) SoundPath(name string) string {
	if !a.opt.Sound || name == "" || filepath.Base(name) != name {
		return ""
	}
	return filepath.Join(a.assets, "sounds", name+".wav")
}

func (a *App) Tick(in Input) Frame {
	now := a.millis()
	if a.poll != nil && now >= a.pollAt {
		a.pollAt = now + 250
		if cmd := a.poll(); cmd != "" {
			a.Command(cmd)
		}
	}
	f := Frame{ShowSettings: a.show, Quit: a.quit}
	a.show = false
	if a.paused || a.quit || in.Screen.Empty() {
		return f
	}
	form := a.opt.Form
	a.advance(in, now)
	if form != a.opt.Form {
		a.save()
	}
	if a.opt.Sound {
		f.Sound = a.pendingSound
	}
	a.pendingSound = ""
	a.paint(&f, in, now)
	return f
}
