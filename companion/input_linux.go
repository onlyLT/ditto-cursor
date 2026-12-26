package main

import "image"

// Only the two button notifications are selected. Use a separate connection
// so GTK keeps ownership of its event mask, queue, grabs and dispatch.
const (
	xiRawPress    = 15
	xiRawRelease  = 16
	xGenericEvent = 35
)

type xiMask struct {
	device, length int32
	bits           *byte
}

// XGenericEventCookie occupies the beginning of an XEvent union. The tail
// reserves the remainder of sizeof(XEvent) (24 longs, LP64).
type xEventCookie struct {
	kind             int32
	serial           uintptr
	sent             int32
	display          uintptr
	extension, event int32
	cookie           uint32
	data             *xiButton
	_                [17]uintptr
}

type xiButton struct {
	kind                   int32
	serial                 uintptr
	sent                   int32
	display                uintptr
	extension, event       int32
	timestamp              uintptr
	device, source, detail int32
}

type xiAPI struct {
	Open      func(uintptr) uintptr                               `c:"XOpenDisplay"`
	Close     func(uintptr) int32                                 `c:"XCloseDisplay"`
	Root      func(uintptr) uintptr                               `c:"XDefaultRootWindow"`
	Extension func(uintptr, string, *int32, *int32, *int32) int32 `c:"XQueryExtension"`
	Version   func(uintptr, *int32, *int32) int32                 `c:"XIQueryVersion"`
	Select    func(uintptr, uintptr, *xiMask, int32) int32        `c:"XISelectEvents"`
	Pending   func(uintptr) int32                                 `c:"XPending"`
	Next      func(uintptr, *xEventCookie) int32                  `c:"XNextEvent"`
	GetData   func(uintptr, *xEventCookie) int32                  `c:"XGetEventData"`
	FreeData  func(uintptr, *xEventCookie)                        `c:"XFreeEventData"`
}

type buttonStream struct {
	api     xiAPI
	display uintptr
	opcode  int32
}

// If XInput2 is unavailable we still have the GDK position and button mask.
// Raw presses catch short clicks and the wheel between consecutive frames.
func (s *buttonStream) open() {
	if loadLinuxAPI("libXi.so.6", &s.api) != nil {
		return
	}
	d := s.api.Open(0)
	if d == 0 {
		return
	}
	var event, code int32
	major, minor := int32(2), int32(1)
	if s.api.Extension(d, "XInputExtension", &s.opcode, &event, &code) != 0 &&
		s.api.Version(d, &major, &minor) == 0 && major >= 2 {
		bits := [3]byte{0, 1 << (xiRawPress % 8), 1 << (xiRawRelease % 8)}
		mask := xiMask{1, int32(len(bits)), &bits[0]} // XIAllMasterDevices
		if s.api.Select(d, s.api.Root(d), &mask, 1) == 0 {
			s.display = d
			return
		}
	}
	s.api.Close(d)
}

func (s *buttonStream) close() {
	if s.display != 0 {
		s.api.Close(s.display)
	}
}

func (s *buttonStream) read(in *Input) {
	d := s.display
	if d == 0 {
		return
	}
	var e xEventCookie
	for n := s.api.Pending(d); n > 0; n-- {
		s.api.Next(d, &e)
		if e.kind != xGenericEvent || e.extension != s.opcode ||
			(e.event != xiRawPress && e.event != xiRawRelease) || s.api.GetData(d, &e) == 0 {
			continue
		}
		if e.data != nil {
			button := e.data.detail
			if button >= 1 && button <= 3 {
				bit := [...]int{0, 1, 4, 2}[button]
				if e.event == xiRawPress {
					in.Press |= bit
				} else {
					in.Release |= bit
				}
			} else if e.event == xiRawPress {
				if button == 4 {
					in.Wheel++
				}
				if button == 5 {
					in.Wheel--
				}
			}
		}
		s.api.FreeData(d, &e)
	}
}

func (g *gtkAPI) sample(display, root uintptr, stream *buttonStream) (Input, bool) {
	var in Input
	var x, y int32
	var state uint32
	var r gdkRectangle
	pointer := g.Pointer(g.Seat(display))
	if pointer == 0 {
		return in, false
	}
	g.Position(root, pointer, &x, &y, &state)
	monitor := g.Monitor(display, x, y)
	if monitor == 0 {
		return in, false
	}
	g.Workarea(monitor, &r)
	if r.width <= 0 || r.height <= 0 {
		return in, false
	}
	in.X, in.Y = int(x), int(y)
	in.Screen = image.Rect(int(r.x), int(r.y), int(r.x+r.width), int(r.y+r.height))
	in.Scale = float64(max(1, g.Scale(monitor)))
	// GDK button 1 is left, 2 middle and 3 right. Ignore all other fields.
	in.Buttons = int((state>>8)&1 | (state>>9)&2 | (state>>7)&4)
	stream.read(&in)
	return in, true
}
