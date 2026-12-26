package main

import (
	"context"
	"errors"
	"fmt"
	"image"
	"os"
	"os/exec"
	"strings"
	"sync/atomic"
	"time"
	"unsafe"

	"github.com/ebitengine/purego"
)

// A GTK popup is an override-redirect X11 window, so no title bar, task
// switcher entry or window-manager animation interferes with the follow path.
type overlay struct {
	g                              *gtkAPI
	window, native, screen, visual uintptr
	last                           *image.RGBA
	x, y, side                     int
	surface                        uintptr
	emptyInput                     uintptr
	raised                         time.Time
	shaped                         bool
}

func (o *overlay) create(g *gtkAPI) {
	o.g = g
	o.screen = g.Screen()
	o.visual = g.Visual(o.screen)
	o.window = g.Window(1) // GTK_WINDOW_POPUP
	g.Title(o.window, "Ditto Cursor")
	g.Focusable(o.window, 0)
	g.Above(o.window, 1)
	g.Paintable(o.window, 1)
	if o.visual != 0 {
		g.SetVisual(o.window, o.visual)
	}
	g.Realize(o.window)
	o.native = g.Native(o.window)
	o.emptyInput = g.EmptyRegion()
	g.PassThrough(o.native, 1)
	g.InputShape(o.native, o.emptyInput, 0, 0)
	g.on(o.window, "draw", func(_ uintptr, cr uintptr, _ uintptr) uintptr {
		if o.surface != 0 {
			g.Operator(cr, 1) // CAIRO_OPERATOR_SOURCE replaces old transparent pixels too.
			g.Source(cr, o.surface, 0, 0)
			g.Paint(cr)
		}
		return 1
	})
}

func (o *overlay) close() {
	o.g.Destroy(o.window)
	o.g.FreeRegion(o.emptyInput)
	if o.surface != 0 {
		o.g.FreeSurface(o.surface)
	}
}

// RGBA and Cairo ARGB32 both store premultiplied color. Copy into Cairo's
// own storage, swapping R and B for little-endian Linux (amd64 / arm64).
func (g *gtkAPI) upload(surface uintptr, img *image.RGBA) {
	w, h := img.Rect.Dx(), img.Rect.Dy()
	g.Flush(surface)
	dst := unsafe.Slice(g.Data(surface), w*h*4)
	for y := 0; y < h; y++ {
		src := img.Pix[y*img.Stride : y*img.Stride+4*w]
		row := dst[y*w*4 : (y+1)*w*4]
		for j := 0; j < len(row); j += 4 {
			row[j], row[j+1], row[j+2], row[j+3] = src[j+2], src[j+1], src[j], src[j+3]
		}
	}
	g.Dirty(surface)
}

func (o *overlay) present(f Frame) {
	g := o.g
	if f.Pixels == nil {
		if o.last != nil {
			g.Hide(o.window)
			o.last = nil
		}
		return
	}
	first := o.last == nil
	resized := first || o.side != f.Side
	if resized {
		g.Resize(o.window, int32(f.Side), int32(f.Side))
		o.side = f.Side
	}
	if first || o.x != f.X || o.y != f.Y {
		g.Move(o.window, int32(f.X), int32(f.Y))
		o.x, o.y = f.X, f.Y
	}
	// Without a compositor, use a binary X shape rather than a black box.
	shaped := o.visual == 0 || g.Composite(o.screen) == 0
	reshape := shaped != o.shaped || (shaped && o.last != f.Pixels)
	if o.last != f.Pixels || shaped != o.shaped {
		bounds := f.Pixels.Bounds()
		if first || o.last.Bounds() != bounds {
			if o.surface != 0 {
				g.FreeSurface(o.surface)
			}
			o.surface = g.NewSurface(0, int32(bounds.Dx()), int32(bounds.Dy()))
		}
		g.upload(o.surface, f.Pixels)
		scale := float64(bounds.Dx()) / float64(f.Side)
		g.DeviceScale(o.surface, scale, scale)
		if shaped {
			region := g.Region(o.surface)
			g.Shape(o.native, region, 0, 0)
			g.FreeRegion(region)
		} else if o.shaped {
			g.Shape(o.native, 0, 0, 0)
		}
		o.shaped = shaped
		o.last = f.Pixels
		g.QueueDraw(o.window)
	}
	if first {
		g.Show(o.window)
	}
	// GDK's pass-through flag alone doesn't cover other processes. Keep
	// the server-side input region empty across map, resize and reshaping.
	if resized || reshape {
		g.InputShape(o.native, o.emptyInput, 0, 0)
	}
	if first || time.Since(o.raised) > time.Second {
		g.Raise(o.native)
		o.raised = time.Now()
	}
}

type linuxPanel struct {
	g            *gtkAPI
	app          *App
	window, tray uintptr
	controls     map[string]uintptr
	syncing      bool
	changed      time.Time
	lastOptions  options
	lastPaused   bool
}

func (p *linuxPanel) refresh() {
	p.syncing = true
	defer func() { p.syncing = false }()
	for _, item := range p.app.Menu() {
		w := p.controls[item.ID]
		if w == 0 {
			continue
		}
		switch item.ID {
		case "double", "sound", "pause":
			var n int32
			if item.Checked {
				n = 1
			}
			if p.g.Checked(w) != n {
				p.g.CheckState(w, n)
			}
		default:
			for i, child := range item.Children {
				if child.Checked && p.g.Active(w) != int32(i) {
					p.g.Select(w, int32(i))
				}
			}
		}
	}
	p.lastOptions, p.lastPaused = p.app.opt, p.app.paused
}

func (p *linuxPanel) invoke(id string) {
	if p.syncing {
		return
	}
	p.app.Command(id)
	p.changed = time.Now()
	p.refresh()
}

func (p *linuxPanel) show() {
	p.refresh()
	p.g.Show(p.window)
	p.g.Present(p.window)
}

func (p *linuxPanel) create(a *App, g *gtkAPI, player string) {
	p.g, p.app, p.controls = g, a, make(map[string]uintptr)
	p.window = g.Window(0)
	g.Title(p.window, "Ditto Cursor · 桌面伙伴")
	box := g.Box(1, 10)
	g.Border(box, 20)
	g.Add(p.window, box)
	header := g.Box(0, 10)
	g.Pack(box, header, 0, 0, 0)
	if img := a.Icon(); img != nil {
		w, h := int32(img.Rect.Dx()), int32(img.Rect.Dy())
		surface := g.NewSurface(0, w, h)
		g.upload(surface, img)
		icon := g.Pixbuf(surface, 0, 0, w, h)
		g.FreeSurface(surface)
		g.Icon(p.window, icon)
		// Some shells don't host legacy tray icons. Re-launching the binary
		// always brings back this same window, even on those desktops.
		p.tray = g.Tray(icon)
		g.Tooltip(p.tray, "Ditto Cursor · 打开设置")
		g.on(p.tray, "activate", func() { p.show() })
		g.on(p.tray, "popup-menu", func() { p.show() })
		if w <= 64 {
			g.Pack(header, g.Image(icon), 0, 0, 0)
		}
		g.Unref(icon)
	}
	g.Pack(header, g.Label("Ditto Cursor  ·  百变怪桌面伙伴"), 1, 1, 0)
	actions := g.Box(0, 8)
	g.Pack(box, actions, 0, 0, 0)
	toggles, footer := g.Box(0, 12), g.Box(0, 8)
	for _, item := range a.Menu() {
		switch item.ID {
		case "":
			continue
		case "random", "reset", "quit":
			button := g.Button(item.Label)
			row := actions
			if item.ID == "quit" {
				row = footer
			}
			g.Pack(row, button, 1, 1, 0)
			g.on(button, "clicked", func() { p.invoke(item.ID) })
		case "double", "sound", "pause":
			w := g.Check(item.Label)
			p.controls[item.ID] = w
			if item.ID == "sound" && player == "" {
				g.Sensitive(w, 0)
			}
			g.Pack(toggles, w, 0, 0, 0)
			g.on(w, "toggled", func() { p.invoke(item.ID) })
		default:
			row := g.Box(0, 8)
			w := g.Combo()
			p.controls[item.ID] = w
			for _, child := range item.Children {
				g.Append(w, child.Label)
			}
			g.Pack(row, g.Label(item.Label), 0, 0, 0)
			g.Pack(row, w, 1, 1, 0)
			g.Pack(box, row, 0, 0, 0)
			g.on(w, "changed", func() {
				i := int(g.Active(w))
				if i >= 0 && i < len(item.Children) {
					p.invoke(item.Children[i].ID)
				}
			})
		}
	}
	g.Pack(box, toggles, 0, 0, 0)
	if player == "" {
		g.Pack(box, g.Label("播放动作音效需要 paplay 或 pw-play。"), 0, 0, 0)
	}
	g.Pack(box, g.Label("收起后继续跟随，重新运行可打开设置。"), 0, 0, 0)
	hide := g.Button("收起设置")
	g.Pack(footer, hide, 1, 1, 0)
	g.Pack(box, footer, 0, 0, 0)
	g.on(hide, "clicked", func() { g.Hide(p.window) })
	g.on(p.window, "delete-event", func() uintptr { g.Hide(p.window); return 1 })
	p.show()
}

func (p *linuxPanel) close() {
	if p.tray != 0 {
		p.g.IconVisible(p.tray, 0)
		p.g.Unref(p.tray)
	}
	p.g.Destroy(p.window)
}

func waylandNotice(g *gtkAPI, msg string) {
	w := g.Window(0)
	g.Title(w, "Ditto Cursor · Wayland")
	box := g.Box(1, 14)
	g.Border(box, 22)
	g.Add(w, box)
	g.Pack(box, g.Label(msg), 0, 0, 0)
	g.Pack(box, g.Link("https://github.com/onlyLT/ditto-cursor", "查看 GNOME 扩展和其他版本"), 0, 0, 0)
	g.Pack(box, g.Link("https://onlylt.github.io/ditto-cursor/", "在线试玩"), 0, 0, 0)
	button := g.Button("关闭")
	g.Pack(box, button, 0, 0, 0)
	g.on(button, "clicked", func() { g.Destroy(w) })
	g.on(w, "destroy", func() { g.Quit() })
	g.Show(w)
	g.Main()
}

func runHost(a *App) error {
	wayland := strings.EqualFold(os.Getenv("XDG_SESSION_TYPE"), "wayland") ||
		(os.Getenv("WAYLAND_DISPLAY") != "" && os.Getenv("XDG_SESSION_TYPE") != "x11")
	const notice = "此版本需要 X11 桌面，无法在 Wayland 跨应用跟随。\n请改用 GNOME 扩展，或在登录界面选择 Xorg 会话。"
	var g gtkAPI
	if err := loadLinuxAPI("libgtk-3.so.0", &g); err != nil {
		return fmt.Errorf("需要 GTK 3.22 或更新的 GTK 3: %w", err)
	}
	if !wayland {
		g.Backends("x11")
	}
	if g.Init(0, 0) == 0 {
		if wayland {
			return errors.New(notice)
		}
		return errors.New("未连接到 X11 图形会话，请从桌面内启动 Ditto Cursor")
	}
	if wayland {
		waylandNotice(&g, notice)
		return nil
	}
	display, root := g.Display(), g.Root()
	if g.InputShapes(display) == 0 {
		return errors.New("X 服务器不支持点击穿透，已停止运行")
	}
	var stream buttonStream
	stream.open()
	defer stream.close()

	var pet overlay
	pet.create(&g)
	defer pet.close()
	player, err := exec.LookPath("paplay")
	if err != nil {
		player, _ = exec.LookPath("pw-play")
	}
	var playing atomic.Bool
	var panel linuxPanel
	panel.create(a, &g, player)
	defer panel.close()

	g.Timeout(16, purego.NewCallback(func() uintptr {
		in, ok := g.sample(display, root, &stream)
		// Selecting an option must not immediately overwrite the morph pose.
		if !ok || time.Since(panel.changed) < 100*time.Millisecond {
			in.Buttons, in.Press, in.Release, in.Wheel = 0, 0, 0, 0
		}
		f := a.Tick(in)
		if f.Quit {
			g.Quit()
			return 0
		}
		if f.ShowSettings {
			panel.show()
		}
		if g.IsVisible(panel.window) != 0 && (panel.lastOptions != a.opt || panel.lastPaused != a.paused) {
			panel.refresh()
		}
		pet.present(f)
		if f.Sound != "" && player != "" {
			if path := a.SoundPath(f.Sound); path != "" && playing.CompareAndSwap(false, true) {
				go func() {
					defer playing.Store(false)
					ctx, cancel := context.WithTimeout(context.Background(), 3*time.Second)
					defer cancel()
					_ = exec.CommandContext(ctx, player, path).Run()
				}()
			}
		}
		return 1
	}), 0)
	g.Main()
	return nil
}
