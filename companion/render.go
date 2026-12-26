package main

import (
	"fmt"
	"image"
	"image/png"
	"math"
	"os"
	"path/filepath"

	"golang.org/x/image/draw"
)

// The desktop and mini editions already ship two kinds of sprite sheets.
// Only the active sheet and the last rendered frame need to stay in memory.
type atlas struct{ style, form int }

func (at atlas) filename() string {
	return fmt.Sprintf([]string{"s%d.png", "v%d.png", "form-%d.png"}[at.style], at.form)
}
func (at atlas) cell() int {
	if at.style == 2 {
		return 64
	}
	return 168
}
func (at atlas) load(root string) (image.Image, error) {
	path := filepath.Join(root, at.filename())
	f, err := os.Open(path)
	if err != nil {
		return nil, err
	}
	defer f.Close()
	src, err := png.Decode(f)
	if err != nil {
		return nil, err
	}
	want := image.Rect(0, 0, 1344, 1344)
	if at.style == 2 {
		want = image.Rect(0, 0, 1536, 768)
	}
	if src.Bounds() != want {
		return nil, fmt.Errorf("unexpected sheet size: %s", path)
	}
	return src, nil
}

type sprite struct {
	atlas
	row, col              int
	flip                  bool
	side, height, opacity int
}

type renderer struct {
	root         string
	sheet        image.Image
	last         sprite
	pixels, icon *image.RGBA
}

func (r *renderer) render(s sprite) (*image.RGBA, error) {
	if r.pixels != nil && s == r.last {
		return r.pixels, nil
	}
	if r.sheet == nil || s.atlas != r.last.atlas {
		sheet, err := s.atlas.load(r.root)
		if err != nil {
			return nil, err
		}
		r.sheet = sheet
	}
	dst := image.NewRGBA(image.Rect(0, 0, s.side, s.side))
	cell := s.cell()
	src := image.Rect(0, 0, cell, cell).Add(image.Pt(s.col*cell, s.row*cell))
	y := (s.side - s.height) / 2
	dr := image.Rect(0, y, s.side, y+s.height)
	if s.style == 2 {
		draw.NearestNeighbor.Scale(dst, dr, r.sheet, src, draw.Src, nil)
	} else {
		draw.BiLinear.Scale(dst, dr, r.sheet, src, draw.Src, nil)
	}
	if s.flip {
		for y := 0; y < s.side; y++ {
			for x := 0; x < s.side/2; x++ {
				i, j := y*dst.Stride+4*x, y*dst.Stride+4*(s.side-1-x)
				for k := 0; k < 4; k++ {
					dst.Pix[i+k], dst.Pix[j+k] = dst.Pix[j+k], dst.Pix[i+k]
				}
			}
		}
	}
	if s.opacity < 255 {
		for i, v := range dst.Pix {
			dst.Pix[i] = byte((int(v)*s.opacity + 127) / 255)
		}
	}
	r.pixels, r.last = dst, s
	return dst, nil
}

func (a *App) Icon() *image.RGBA {
	if a.art.icon == nil {
		ic, err := a.art.render(sprite{side: 48, height: 48, opacity: 255})
		if err != nil {
			return image.NewRGBA(image.Rect(0, 0, 48, 48))
		}
		a.art.icon = ic
	}
	return a.art.icon
}

func (a *App) selectSprite(in Input, t int64) (s sprite) {
	m := &a.motion
	s.form, s.style = a.opt.Form, a.opt.Style
	size := float64(sizes[a.opt.Size])
	near := math.Hypot(m.x-float64(in.X), m.y-float64(in.Y)) / size
	// As the pointer catches the pet it fades, leaving the click point visible.
	s.opacity = int(math.Round(255 * opacities[a.opt.Opacity] * (.32 + .68*smooth((near-.32)/.56))))
	scale := clamp(in.Scale, 1, 4)
	p := m.action
	t0 := max(int64(0), t-m.started)
	u := clamp(float64(t0)/float64(clips[p].duration), 0, .9999)
	moving := t-m.lastMove < 100 || math.Hypot(m.vx, m.vy) > 85
	if p == morph && u < .5 {
		s.form = m.formBefore
	}
	if p == spin {
		s.flip = m.reverse
	}
	if s.style == 2 {
		s.side = int(math.Round(size * 64 / 36 * scale))
		s.height = s.side
		if p == idle && moving {
			p = right
			if m.vx < 0 {
				p = left
			}
		}
		s.row = int(p)
		switch p {
		case idle, left, right, drag, hold, sleep:
			s.col = int((t0 * 24 / clips[p].duration) % 24)
		default:
			s.col = int(u * 24)
		}
		return
	}

	s.side = int(math.Round(size * 1.65 * scale))
	s.height = s.side
	switch p {
	case idle:
		s.col = (int(math.Round(m.yaw*4/math.Pi))%8 + 8) % 8
		if moving && (s.col == 1 || s.col == 7 || s.col == 2 || s.col == 6) {
			s.row, s.flip, s.col = 7, s.col > 4, int(m.gait*8)
		}
	case hold:
		s.row, s.col = 6, 1
	case drag:
		s.row, s.col, s.flip = 6, 2, in.X < m.press.X
	case sleep:
		s.row, s.col = 6, 3
	case morph:
		s.row, s.col = 6, 4+int(u*4)
	default:
		s.row = map[pose]int{tap: 1, copyPose: 2, bubble: 3, spin: 4, dizzy: 5}[p]
		s.col = int(u * 8)
	}
	if (p == idle && !moving) || p == sleep {
		breath := (1 + math.Sin(float64(t)/420)) * .5
		s.height -= int(math.Round(float64(s.side) * .035 * breath))
	}
	return
}

func (a *App) paint(f *Frame, in Input, t int64) {
	s := a.selectSprite(in, t)
	scale := clamp(in.Scale, 1, 4)
	f.Side = int(math.Round(float64(s.side) / scale))
	f.X = int(math.Round(a.motion.x)) - f.Side/2
	f.Y = int(math.Round(a.motion.y)) - f.Side/2
	pixels, err := a.art.render(s)
	if err != nil {
		fmt.Fprintln(os.Stderr, "Ditto Cursor:", err)
		f.Quit = true
		return
	}
	f.Pixels = pixels
}
