package main

import (
	"bytes"
	"image"
	"testing"
	"unsafe"
)

// No display server or global input subscription is needed to check the
// LP64 Xlib layout, short clicks, wheel direction and cookie ownership.
func TestXInputButtonStream(t *testing.T) {
	if unsafe.Sizeof(xEventCookie{}) != 192 || unsafe.Offsetof(xEventCookie{}.data) != 48 ||
		unsafe.Offsetof(xiButton{}.detail) != 56 || unsafe.Sizeof(xiMask{}) != 16 {
		t.Fatal("unexpected Xlib ABI")
	}
	s := buttonStream{display: 1, opcode: 135}
	events := []struct{ kind, button int32 }{
		{xiRawPress, 1}, {xiRawRelease, 1}, {xiRawPress, 2}, {xiRawPress, 3},
		{xiRawPress, 4}, {xiRawRelease, 4}, {xiRawPress, 5}, {xiRawPress, 5},
	}
	n, freed := 0, 0
	s.api.Pending = func(uintptr) int32 { return int32(len(events)) }
	s.api.Next = func(_ uintptr, e *xEventCookie) int32 {
		*e = xEventCookie{kind: xGenericEvent, extension: s.opcode, event: events[n].kind}
		return 0
	}
	s.api.GetData = func(_ uintptr, e *xEventCookie) int32 {
		e.data = &xiButton{detail: events[n].button}
		n++
		return 1
	}
	s.api.FreeData = func(_ uintptr, e *xEventCookie) { freed++; e.data = nil }
	var in Input
	s.read(&in)
	if in.Press != 7 || in.Release != 1 || in.Wheel != -1 || freed != len(events) {
		t.Fatalf("button stream %+v, freed %d cookies", in, freed)
	}
}

func TestGDKSample(t *testing.T) {
	var state uint32
	g := gtkAPI{
		Seat:    func(uintptr) uintptr { return 1 },
		Pointer: func(uintptr) uintptr { return 2 },
		Position: func(_, _ uintptr, x, y *int32, buttons *uint32) uintptr {
			*x, *y, *buttons = -520, 200, state
			return 0
		},
		Monitor:  func(uintptr, int32, int32) uintptr { return 1 },
		Workarea: func(_ uintptr, r *gdkRectangle) { *r = gdkRectangle{-1440, 30, 1440, 860} },
		Scale:    func(uintptr) int32 { return 2 },
	}
	for raw, want := range map[uint32]int{1 << 8: 1, 1 << 9: 4, 1 << 10: 2, 0xff: 0} {
		state = raw
		in, ok := g.sample(0, 0, &buttonStream{})
		if !ok || in.X != -520 || in.Y != 200 || in.Buttons != want || in.Scale != 2 || in.Screen != image.Rect(-1440, 30, 0, 890) {
			t.Fatalf("wrong logical coordinates or mask: %+v", in)
		}
	}
}

func TestCairoUpload(t *testing.T) {
	var data [8]byte
	g := gtkAPI{Data: func(uintptr) *byte { return &data[0] }, Flush: func(uintptr) {}, Dirty: func(uintptr) {}}
	tile := image.NewRGBA(image.Rect(0, 0, 4, 4)).SubImage(image.Rect(1, 1, 2, 3)).(*image.RGBA)
	copy(tile.Pix, []byte{75, 20, 1, 90})
	copy(tile.Pix[tile.Stride:], []byte{80, 45, 30, 100})
	g.upload(0, tile)
	if !bytes.Equal(data[:], []byte{1, 20, 75, 90, 30, 45, 80, 100}) {
		t.Fatalf("invalid Cairo data %v", data)
	}
}
