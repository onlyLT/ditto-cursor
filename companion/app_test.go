package main

import (
	"image"
	"math"
	"os"
	"path/filepath"
	"testing"
)

func sampleApp() (*App, Input) {
	a := newApp("", "")
	p := Input{X: 700, Y: 400, Scale: 1, Screen: image.Rect(0, 0, 1440, 900)}
	a.advance(p, 0)
	return a, p
}

func TestPointerActions(t *testing.T) {
	for _, test := range []struct {
		name           string
		buttons, wheel int
		want           pose
	}{
		{"right", 2, 0, copyPose}, {"middle", 4, 0, bubble}, {"up", 0, 1, spin}, {"down", 0, -1, spin},
	} {
		t.Run(test.name, func(t *testing.T) {
			a, p := sampleApp()
			p.Buttons, p.Wheel = test.buttons, test.wheel
			a.advance(p, 10)
			if a.motion.action != test.want || a.motion.reverse != (test.wheel > 0) {
				t.Fatal(a.motion)
			}
			p.Buttons, p.Wheel = 0, 0
			a.advance(p, 1600)
			if a.motion.action != idle {
				t.Fatal("one-shot did not end")
			}
		})
	}
}
func TestBetweenFramesAndDoubleClick(t *testing.T) {
	a, p := sampleApp()
	p.Press, p.Release = 1, 1
	a.advance(p, 50)
	if a.motion.action != tap || a.motion.down {
		t.Fatal("short click missed")
	}
	a.advance(p, 220)
	if a.motion.action != morph || a.opt.Form == 0 {
		t.Fatal("no change on double click")
	}
	if a.selectSprite(p, 250).form != 0 || a.selectSprite(p, 760).form != a.opt.Form {
		t.Fatal("morph did not swap at midpoint")
	}
	old := a.opt.Form
	a.Command("double")
	a.advance(p, 1300)
	a.advance(p, 1480)
	if a.opt.Form != old || a.motion.action != tap {
		t.Fatal("disabled double click changed form")
	}
	for i := 0; i < 80; i++ {
		last := a.opt.Form
		a.Command("random")
		if last == a.opt.Form || !a.opt.valid() {
			t.Fatal("random must choose a different form")
		}
	}
}
func TestHoldDragShakeAndSleep(t *testing.T) {
	a, p := sampleApp()
	p.Buttons = 1
	a.advance(p, 10)
	a.advance(p, 470)
	if a.motion.action != hold {
		t.Fatal("did not flatten")
	}
	p.X -= 85
	a.advance(p, 490)
	if a.motion.action != drag || !a.selectSprite(p, 490).flip {
		t.Fatal("missing leftward stretch")
	}
	p.Buttons = 0
	a.advance(p, 510)
	if a.motion.action != tap || a.motion.down {
		t.Fatal("missing release")
	}
	a.advance(p, 13020)
	if a.motion.action != sleep {
		t.Fatal("sleep timeout")
	}
	p.X++
	a.advance(p, 13040)
	if a.motion.action != idle {
		t.Fatal("still asleep")
	}
	a, p = sampleApp()
	for i, x := range []int{820, 700, 820, 700} {
		p.X = x
		a.advance(p, int64(40+i*60))
	}
	if a.motion.action != dizzy {
		t.Fatal("no shake reaction")
	}
}
func TestPositionAndScaling(t *testing.T) {
	a, p := sampleApp()
	x := a.motion.x
	p.X += 250
	a.advance(p, 17)
	if !(x < a.motion.x && a.motion.x < x+250) {
		t.Fatal("follow should ease toward target")
	}
	for _, b := range []image.Rectangle{image.Rect(-1440, -900, 0, 0), image.Rect(0, 0, 1440, 900)} {
		p.Screen = b
		for _, pt := range []image.Point{b.Min, b.Max.Sub(image.Pt(1, 1))} {
			p.X, p.Y = pt.X, pt.Y
			a.advance(p, a.motion.lastTick+400)
			if !image.Pt(int(a.motion.x), int(a.motion.y)).In(b.Inset(24)) {
				t.Fatal("edge clipping", a.motion)
			}
		}
	}
	f := a.selectSprite(p, 5000)
	p.Scale = 2
	if math.Abs(float64(a.selectSprite(p, 5000).side-2*f.side)) > 1 {
		t.Fatal("backing scale")
	}
}
func TestCommandsAndPreferences(t *testing.T) {
	path := filepath.Join(t.TempDir(), "prefs.json")
	a := newApp("", path)
	for _, cmd := range []string{"form:8", "style:1", "speed:2", "size:3", "opacity:2", "sound", "double"} {
		a.Command(cmd)
	}
	want := options{Form: 8, Style: 1, Speed: 2, Size: 3, Opacity: 2, Sound: true}
	if newApp("", path).opt != want {
		t.Fatal("settings not restored")
	}
	for _, invalid := range []string{"style:9", "size:-1", "speed:3", "form:10", "unknown"} {
		a.Command(invalid)
	}
	if a.opt != want {
		t.Fatal("invalid settings accepted")
	}
	a.Command("pause")
	a.Command("settings")
	if f := a.Tick(Input{Screen: image.Rect(0, 0, 800, 600)}); f.Pixels != nil || !f.ShowSettings {
		t.Fatal("pause must hide pet, not controls")
	}
	a.Command("quit")
	if !a.Tick(Input{}).Quit {
		t.Fatal("must quit even with no connected display")
	}
	if err := os.WriteFile(path, []byte("{\"Form\":999}"), 0600); err != nil {
		t.Fatal(err)
	}
	if newApp("", path).opt != defaults() {
		t.Fatal("bad preferences should fall back to defaults")
	}
}
func TestOriginalArt(t *testing.T) {
	if _, err := os.Stat("build/assets/s0.png"); os.IsNotExist(err) {
		t.Skip("stage assets with python3 build.py --assets")
	}
	if err := selfTest("build/assets"); err != nil {
		t.Fatal(err)
	}
	a, p := sampleApp()
	a.art.root = "build/assets"
	p.Scale = 2
	f := a.Tick(p)
	if f.Pixels == nil || f.Side == 0 || f.Pixels.Bounds().Dx() < 2*f.Side-1 {
		t.Fatal("invalid output")
	}
	for i := 0; i < len(f.Pixels.Pix); i += 4 {
		v := f.Pixels.Pix[i : i+4]
		if v[0] > v[3] || v[1] > v[3] || v[2] > v[3] {
			t.Fatal("not premultiplied")
		}
	}
}
