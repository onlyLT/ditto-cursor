package main

import (
	"bytes"
	"image"
	"runtime"
	"testing"
	"unsafe"

	"github.com/ebitengine/purego"
	"github.com/ebitengine/purego/objc"
)

// Exercise both Objective-C calling conventions (Intel stret and Apple
// Silicon HFA) without opening a window, touching input, or starting NSApp.
func TestCocoaBridge(t *testing.T) {
	runtime.LockOSThread()
	defer runtime.UnlockOSThread()
	if _, err := purego.Dlopen("/System/Library/Frameworks/Cocoa.framework/Cocoa", purego.RTLD_GLOBAL|purego.RTLD_LAZY); err != nil {
		t.Fatal(err)
	}
	pool := ns("NSAutoreleasePool").Send(sel("new"))
	defer pool.Send(sel("drain"))
	rect := nsRect{X: -1024.5, Y: 100, W: 1024, H: 768}
	value := ns("NSValue").Send(sel("valueWithRect:"), rect)
	if got := objc.Send[nsRect](value, sel("rectValue")); got != rect {
		t.Fatalf("screen geometry changed: got %+v, want %+v", got, rect)
	}

	// A Retina tile with padding between rows, transparent at top left.
	atlas := image.NewRGBA(image.Rect(0, 0, 4, 4))
	tile := atlas.SubImage(image.Rect(1, 1, 3, 3)).(*image.RGBA)
	want := []byte{0, 0, 0, 0, 72, 12, 25, 96, 10, 20, 30, 40, 255, 255, 255, 255}
	copy(tile.Pix, want[:8])
	copy(tile.Pix[tile.Stride:], want[8:])
	img := cocoaImage(tile, 1)
	if got := objc.Send[nsPoint](img, sel("size")); got.X != 1 || got.Y != 1 {
		t.Fatalf("backing scale lost: %+v", got)
	}
	rep := img.Send(sel("representations")).Send(sel("firstObject"))
	if rep.Send(sel("bytesPerRow")) != 8 || rep.Send(sel("pixelsHigh")) != 2 {
		t.Fatal("unexpected bitmap layout")
	}
	data := objc.Send[unsafe.Pointer](rep, sel("bitmapData"))
	if data == nil || !bytes.Equal(unsafe.Slice((*byte)(data), len(want)), want) {
		t.Fatal("AppKit bitmap lost row boundaries or premultiplied alpha")
	}
}
