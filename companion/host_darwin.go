package main

import (
	"fmt"
	"image"
	"math"
	"structs"
	"unsafe"

	"github.com/ebitengine/purego"
	"github.com/ebitengine/purego/objc"
)

// AppKit runs on the process's original OS thread. The timer, menu, and
// read-only NSEvent monitor all deliver their callbacks on that same thread.
type cocoaHost struct {
	app                                 *App
	nsApp, target, status, window, view objc.ID
	sounds                              map[string]objc.ID
	playing                             objc.ID
	lastPixels                          *image.RGBA
	frame                               nsRect
	down, up, buttons, wheel            int
	reopen                              bool
}

type nsPoint struct {
	_    structs.HostLayout
	X, Y float64
}

type nsRect struct {
	_          structs.HostLayout
	X, Y, W, H float64
}

// Avoid taking the Objective-C runtime's selector registration lock per frame.
var cocoaNames = make(map[string]objc.SEL)

func sel(name string) objc.SEL {
	s := cocoaNames[name]
	if s == 0 {
		s = objc.RegisterName(name)
		cocoaNames[name] = s
	}
	return s
}

func ns(name string) objc.ID { return objc.ID(objc.GetClass(name)) }

func nsText(s string) objc.ID {
	return ns("NSString").Send(sel("stringWithUTF8String:"), s)
}

func runHost(a *App) error {
	if _, err := purego.Dlopen("/System/Library/Frameworks/Cocoa.framework/Cocoa", purego.RTLD_GLOBAL|purego.RTLD_LAZY); err != nil {
		return fmt.Errorf("loading Cocoa: %w", err)
	}
	pool := ns("NSAutoreleasePool").Send(sel("new"))
	defer pool.Send(sel("drain"))

	h := &cocoaHost{app: a, nsApp: ns("NSApplication").Send(sel("sharedApplication")), sounds: make(map[string]objc.ID)}
	h.nsApp.Send(sel("setActivationPolicy:"), 1) // NSApplicationActivationPolicyAccessory
	controller, err := objc.RegisterClass("DittoCursorController", objc.GetClass("NSObject"), nil, nil, []objc.MethodDef{
		{Cmd: sel("tick:"), Fn: h.tick},
		{Cmd: sel("selectOption:"), Fn: h.selectOption},
		{Cmd: sel("menuNeedsUpdate:"), Fn: h.refreshMenu},
		{Cmd: sel("applicationShouldHandleReopen:hasVisibleWindows:"), Fn: h.handleReopen},
	})
	if err != nil {
		return fmt.Errorf("registering Ditto Cursor controller: %w", err)
	}
	h.target = objc.ID(controller).Send(sel("new"))
	defer h.target.Send(sel("release"))
	h.nsApp.Send(sel("setDelegate:"), h.target)
	defer h.nsApp.Send(sel("setDelegate:"), objc.ID(0))

	h.makePanel()
	defer h.window.Send(sel("release"))
	h.makeStatusItem()
	defer h.status.Send(sel("release"))
	defer ns("NSStatusBar").Send(sel("systemStatusBar")).Send(sel("removeStatusItem:"), h.status)

	// Only button edges and scroll events. No keyboard events, event taps,
	// delivery changes, accessibility requests or mouse interception.
	const mask = 1<<leftDown | 1<<leftUp | 1<<rightDown | 1<<rightUp | 1<<otherDown | 1<<otherUp | 1<<scrollWheel
	handler := objc.NewBlock(h.mouseEvent)
	defer handler.Release()
	monitor := ns("NSEvent").Send(sel("addGlobalMonitorForEventsMatchingMask:handler:"), mask, handler)
	if monitor != 0 {
		defer ns("NSEvent").Send(sel("removeMonitor:"), monitor)
	}
	timer := ns("NSTimer").Send(sel("scheduledTimerWithTimeInterval:target:selector:userInfo:repeats:"),
		1.0/60, h.target, sel("tick:"), objc.ID(0), true)
	h.nsApp.Send(sel("run"))
	timer.Send(sel("invalidate"))
	for _, voice := range h.sounds {
		voice.Send(sel("stop"))
		voice.Send(sel("release"))
	}
	return nil
}

func (h *cocoaHost) makePanel() {
	const (
		nonActivatingPanel  = 1 << 7
		canJoinAllSpaces    = 1 << 0
		stationary          = 1 << 4
		ignoresCycle        = 1 << 6
		fullScreenAuxiliary = 1 << 8
	)
	r := nsRect{W: 1, H: 1}
	w := ns("NSPanel").Send(sel("alloc")).Send(sel("initWithContentRect:styleMask:backing:defer:"), r, nonActivatingPanel, 2, false)
	w.Send(sel("setReleasedWhenClosed:"), false)
	w.Send(sel("setIgnoresMouseEvents:"), true)
	w.Send(sel("setHidesOnDeactivate:"), false)
	w.Send(sel("setExcludedFromWindowsMenu:"), true)
	w.Send(sel("setCollectionBehavior:"), canJoinAllSpaces|stationary|ignoresCycle|fullScreenAuxiliary)
	w.Send(sel("setLevel:"), 25) // NSStatusWindowLevel
	w.Send(sel("setOpaque:"), false)
	w.Send(sel("setHasShadow:"), false)
	w.Send(sel("setBackgroundColor:"), ns("NSColor").Send(sel("clearColor")))
	h.window = w
	h.view = ns("NSImageView").Send(sel("alloc")).Send(sel("initWithFrame:"), r)
	h.view.Send(sel("setImageScaling:"), 1) // NSImageScaleAxesIndependently
	w.Send(sel("setContentView:"), h.view)
	h.view.Send(sel("release"))
}

// AppKit owns the bitmap data. Both image.RGBA and the bitmap representation
// use premultiplied RGBA. Copy each row to also handle a Go atlas subimage.
func cocoaImage(src *image.RGBA, side int) objc.ID {
	if src == nil || src.Rect.Empty() || side <= 0 {
		return 0
	}
	w, h := src.Rect.Dx(), src.Rect.Dy()
	rep := ns("NSBitmapImageRep").Send(sel("alloc")).Send(
		sel("initWithBitmapDataPlanes:pixelsWide:pixelsHigh:bitsPerSample:samplesPerPixel:hasAlpha:isPlanar:colorSpaceName:bytesPerRow:bitsPerPixel:"),
		uintptr(0), w, h, 8, 4, true, false, nsText("NSDeviceRGBColorSpace"), w*4, 32)
	if rep == 0 {
		return 0
	}
	defer rep.Send(sel("release"))
	data := objc.Send[unsafe.Pointer](rep, sel("bitmapData"))
	if data == nil {
		return 0
	}
	dst := unsafe.Slice((*byte)(data), w*h*4)
	for y := 0; y < h; y++ {
		copy(dst[y*w*4:(y+1)*w*4], src.Pix[y*src.Stride:])
	}
	points := nsPoint{X: float64(side), Y: float64(side)}
	rep.Send(sel("setSize:"), points)
	img := ns("NSImage").Send(sel("alloc")).Send(sel("initWithSize:"), points)
	img.Send(sel("addRepresentation:"), rep)
	return img.Send(sel("autorelease"))
}

func (h *cocoaHost) makeStatusItem() {
	bar := ns("NSStatusBar").Send(sel("systemStatusBar"))
	h.status = bar.Send(sel("statusItemWithLength:"), -1.0).Send(sel("retain"))
	button := h.status.Send(sel("button"))
	button.Send(sel("setToolTip:"), nsText("Ditto Cursor · 百变怪"))
	if icon := cocoaImage(h.app.Icon(), 19); icon != 0 {
		button.Send(sel("setImage:"), icon)
	} else {
		button.Send(sel("setTitle:"), nsText("Ditto"))
	}
	menu := ns("NSMenu").Send(sel("new"))
	h.fillMenu(menu, h.app.Menu())
	menu.Send(sel("setDelegate:"), h.target)
	h.status.Send(sel("setMenu:"), menu)
	menu.Send(sel("release"))
}

func (h *cocoaHost) fillMenu(menu objc.ID, items []Item) {
	menu.Send(sel("setAutoenablesItems:"), false)
	for _, it := range items {
		if it.ID == "" && len(it.Children) == 0 {
			menu.Send(sel("addItem:"), ns("NSMenuItem").Send(sel("separatorItem")))
			continue
		}
		item := menu.Send(sel("addItemWithTitle:action:keyEquivalent:"), nsText(it.Label), objc.SEL(0), nsText(""))
		if len(it.Children) != 0 {
			sub := ns("NSMenu").Send(sel("alloc")).Send(sel("initWithTitle:"), nsText(it.Label))
			h.fillMenu(sub, it.Children)
			item.Send(sel("setSubmenu:"), sub)
			sub.Send(sel("release"))
		} else {
			item.Send(sel("setRepresentedObject:"), nsText(it.ID))
			item.Send(sel("setTarget:"), h.target)
			item.Send(sel("setAction:"), sel("selectOption:"))
		}
		if it.Checked {
			item.Send(sel("setState:"), 1)
		}
	}
}

func (h *cocoaHost) refreshMenu(_ objc.ID, _ objc.SEL, menu objc.ID) {
	menu.Send(sel("removeAllItems"))
	h.fillMenu(menu, h.app.Menu())
}

func (h *cocoaHost) selectOption(_ objc.ID, _ objc.SEL, item objc.ID) {
	id := item.Send(sel("representedObject"))
	h.app.Command(objc.Send[string](id, sel("UTF8String")))
}

func (h *cocoaHost) handleReopen(_ objc.ID, _ objc.SEL, _ objc.ID, _ bool) bool {
	h.reopen = true
	return false
}

// NSEventType constants. AppKit delivers these observations asynchronously;
// polling pressedMouseButtons additionally handles releases outside the app.
const (
	leftDown    = 1
	leftUp      = 2
	rightDown   = 3
	rightUp     = 4
	scrollWheel = 22
	otherDown   = 25
	otherUp     = 26
)

func (h *cocoaHost) mouseEvent(_ objc.Block, event objc.ID) {
	if h.app.paused {
		return
	}
	switch event.Send(sel("type")) {
	case leftDown:
		h.down |= 1
	case leftUp:
		h.up |= 1
	case rightDown:
		h.down |= 2
	case rightUp:
		h.up |= 2
	case otherDown, otherUp:
		if event.Send(sel("buttonNumber")) == 2 {
			if event.Send(sel("type")) == otherDown {
				h.down |= 4
			} else {
				h.up |= 4
			}
		}
	case scrollWheel:
		delta := objc.Send[float64](event, sel("scrollingDeltaY"))
		if delta > 0 {
			h.wheel = 1
		} else if delta < 0 {
			h.wheel = -1
		}
	}
}

func (h *cocoaHost) sample() Input {
	if h.app.paused {
		h.buttons, h.down, h.up, h.wheel = 0, 0, 0, 0
		return Input{}
	}
	events := ns("NSEvent")
	pt := objc.Send[nsPoint](events, sel("mouseLocation"))
	buttons := int(events.Send(sel("pressedMouseButtons"))) & 7
	// If both edges fell between samples, pass a complete tap to the engine.
	taps := h.down & h.up &^ (buttons | h.buttons)
	in := Input{X: int(math.Floor(pt.X)), Y: -1 - int(math.Floor(pt.Y)), Scale: 1, Buttons: buttons, Press: taps, Release: taps, Wheel: h.wheel}
	h.buttons, h.down, h.up, h.wheel = buttons, 0, 0, 0
	screens := ns("NSScreen").Send(sel("screens"))
	// Negate Y in virtual desktop space, allowing screens above, below, or
	// to the left of the main display. Only the backing pixels use Retina scale.
	for i, n := 0, int(screens.Send(sel("count"))); i < n; i++ {
		display := screens.Send(sel("objectAtIndex:"), i)
		r := objc.Send[nsRect](display, sel("frame"))
		bounds := image.Rect(int(r.X), int(-r.Y-r.H), int(r.X+r.W), int(-r.Y))
		contains := image.Pt(in.X, in.Y).In(bounds)
		if i == 0 || contains {
			in.Screen = bounds
			in.Scale = objc.Send[float64](display, sel("backingScaleFactor"))
		}
		if contains {
			break
		}
	}
	return in
}

func (h *cocoaHost) play(key string) {
	voice := h.sounds[key]
	if voice == 0 {
		path := h.app.SoundPath(key)
		if path == "" {
			return
		}
		voice = ns("NSSound").Send(sel("alloc")).Send(sel("initWithContentsOfFile:byReference:"), nsText(path), false)
		h.sounds[key] = voice
	}
	h.playing.Send(sel("stop"))
	voice.Send(sel("play"))
	h.playing = voice
}

func (h *cocoaHost) tick(_ objc.ID, _ objc.SEL, _ objc.ID) {
	pool := ns("NSAutoreleasePool").Send(sel("new"))
	defer pool.Send(sel("drain"))
	// Keep servicing the single-instance controls even when paused or while
	// a display disconnect temporarily leaves NSScreen.screens empty.
	f := h.app.Tick(h.sample())
	if f.Quit {
		h.nsApp.Send(sel("stop:"), h.target)
		// Wake nextEventMatchingMask: after stop: from a timer. This event is
		// private to this app's queue and carries no keyboard or mouse input.
		wake := ns("NSEvent").Send(sel("otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:"),
			15, nsPoint{}, 0, 0.0, 0, objc.ID(0), 0, 0, 0)
		h.nsApp.Send(sel("postEvent:atStart:"), wake, true)
		return
	}
	if f.ShowSettings || h.reopen {
		h.reopen = false
		h.status.Send(sel("button")).Send(sel("performClick:"), h.target)
	}
	if f.Pixels == nil {
		if h.lastPixels != nil {
			h.window.Send(sel("orderOut:"), h.target)
			h.playing.Send(sel("stop"))
			h.lastPixels = nil
		}
		return
	}
	if f.Sound != "" {
		h.play(f.Sound)
	}
	if h.lastPixels != f.Pixels || h.frame.W != float64(f.Side) {
		h.view.Send(sel("setImage:"), cocoaImage(f.Pixels, f.Side))
	}
	next := nsRect{X: float64(f.X), Y: float64(-f.Y - f.Side), W: float64(f.Side), H: float64(f.Side)}
	if next != h.frame {
		h.window.Send(sel("setFrame:display:"), next, true)
		h.frame = next
	}
	if h.lastPixels == nil {
		h.window.Send(sel("orderFrontRegardless"))
	}
	h.lastPixels = f.Pixels
}
