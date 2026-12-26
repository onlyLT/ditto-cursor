package main

import (
	"image"
	"math"
	"math/rand/v2"
)

// Keep the order in desktop/Motion.cs: these are also rows of the pixel atlas.
type pose int

const (
	idle pose = iota
	right
	left
	tap
	copyPose
	bubble
	morph
	hold
	drag
	spin
	dizzy
	sleep
)

var clips = [...]struct {
	name     string
	duration int64
}{
	idle: {"", 2100}, right: {"", 610}, left: {"", 610}, tap: {"tap", 630}, copyPose: {"copy", 1250},
	bubble: {"bubble", 1480}, morph: {"morph", 820}, hold: {"hold", 1050}, drag: {"drag", 1050},
	spin: {"spin", 820}, dizzy: {"dizzy", 1550}, sleep: {"sleep", 2150},
}

type motion struct {
	initialized, down, reverse                                 bool
	started, pressedAt, lastTap, lastInput, lastMove, lastTick int64
	formBefore                                                 int
	action                                                     pose
	prev, press, tapped, turn, delta                           image.Point
	buttons, turns                                             int
	firstTurn, lastTurn, lastDizzy                             int64
	travel, x, y, vx, vy, yaw, gait                            float64
}

func clamp(v, low, high float64) float64 { return math.Max(low, math.Min(high, v)) }
func smooth(z float64) float64           { z = clamp(z, 0, 1); return z * z * (3 - 2*z) }
func distance(p, q image.Point) float64  { return math.Hypot(float64(p.X-q.X), float64(p.Y-q.Y)) }
func (a *App) play(p pose, t int64) {
	a.motion.action = p
	a.motion.started = t
	a.pendingSound = clips[p].name
}
func (a *App) choose(form int, t int64) {
	m := &a.motion
	if form < 0 {
		form = rand.IntN(len(names) - 1)
		if form >= a.opt.Form {
			form++
		}
	}
	m.formBefore = a.opt.Form
	a.opt.Form = form
	m.lastInput = t
	m.lastTap = -10000
	m.down = false
	a.play(morph, t)
}

func (a *App) pointer(in Input, p image.Point, t int64) {
	m := &a.motion
	pressed := in.Press | (in.Buttons &^ m.buttons)
	released := in.Release | (m.buttons &^ in.Buttons)
	if pressed != 0 || released != 0 || in.Wheel != 0 {
		m.lastInput = t
	}
	// Preserve a complete click between display ticks; when both edges
	// arrive together the current physical mask decides their order.
	begin := func() {
		m.down = true
		m.press, m.pressedAt = p, t
		a.play(idle, t)
	}
	if pressed&1 != 0 && !m.down {
		begin()
	}
	if released&1 != 0 && m.down {
		m.down = false
		switch {
		case t-m.pressedAt >= 435 || distance(m.press, p) > 7 || m.action == drag || m.action == hold:
			m.lastTap = -10000
			a.play(tap, t)
		case a.opt.Double && t-m.lastTap <= 450 && distance(m.tapped, p) <= 6:
			a.choose(-1, t)
		default:
			m.lastTap, m.tapped = t, p
			a.play(tap, t)
		}
	}
	if pressed&released&in.Buttons&1 != 0 && !m.down {
		begin()
	}
	m.buttons = in.Buttons
	if m.down {
		if distance(m.press, p) > 7 && m.action != drag {
			a.play(drag, t)
		} else if t-m.pressedAt >= 435 && m.action == idle {
			a.play(hold, t)
		}
		return
	}
	if pressed&6 != 0 || in.Wheel != 0 {
		m.lastTap = -10000
	}
	switch {
	case pressed&2 != 0:
		a.play(copyPose, t)
	case pressed&4 != 0:
		a.play(bubble, t)
	case in.Wheel != 0 && (m.action != spin || t-m.started > 380):
		m.reverse = in.Wheel > 0
		a.play(spin, t)
	}
}

func (a *App) shake(p image.Point, t int64) {
	m := &a.motion
	step := distance(m.turn, p)
	if step < 19 {
		return
	}
	d := p.Sub(m.turn)
	dot := float64(d.X*m.delta.X + d.Y*m.delta.Y)
	if t-m.lastTurn > 235 || t-m.firstTurn > 740 {
		m.turns, m.travel, m.firstTurn = 0, 0, t
	} else if dot < -.62*step*distance(m.delta, image.Point{}) {
		m.turns++
	}
	m.delta, m.lastTurn, m.turn = d, t, p
	m.travel += step
	if m.turns >= 3 && m.travel > 250 && t-m.lastDizzy > 1700 {
		m.lastDizzy, m.turns, m.travel = t, 0, 0
		a.play(dizzy, t)
	}
}

// Analytic critically damped spring used by the Windows edition. Unlike
// frame-based lerp, this has the same stopping distance on 60 and 120 Hz.
func spring(x, v, goal, dt, f float64) (float64, float64) {
	gap := x - goal
	d := v + f*gap
	decay := math.Exp(-f * dt)
	return goal + (gap+dt*d)*decay, (v - f*dt*d) * decay
}

func (a *App) advance(in Input, t int64) {
	m := &a.motion
	p := image.Pt(in.X, in.Y)
	b := in.Screen
	size := float64(sizes[a.opt.Size])
	r := math.Min(size*.73, float64(min(b.Dx(), b.Dy()))*.5)
	dx, dy := 18+.58*size, 13+.5*size
	u := smooth((float64(p.X-b.Max.X) + 1.9*(r+dx)) / (1.68 * (r + dx)))
	v := smooth((float64(p.Y-b.Max.Y) + 2.24*(r+dy)) / (2.08 * (r + dy)))
	gx := clamp(float64(p.X)+(1-2*u)*dx-8*math.Sin(v*math.Pi), float64(b.Min.X)+r, float64(b.Max.X)-r)
	gy := clamp(float64(p.Y)+(1-2*v)*dy+8*math.Sin(u*math.Pi), float64(b.Min.Y)+r, float64(b.Max.Y)-r)
	dt := clamp(float64(t-m.lastTick)*.001, 0, .08)
	if !m.initialized {
		m.lastTap, m.lastDizzy, m.lastMove = -10000, -5000, -10000
		m.lastInput = t
	}
	if !m.initialized || t-m.lastTick > 350 || !m.prev.In(b) {
		m.x, m.y, m.vx, m.vy = gx, gy, 0, 0
		m.prev, m.turn, m.initialized = p, p, true
		m.turns, m.travel, m.delta = 0, 0, image.Point{}
	}
	m.lastTick = t
	if m.action != idle && m.action != hold && m.action != drag && m.action != sleep && t-m.started >= clips[m.action].duration {
		m.action = idle
	}
	a.pointer(in, p, t)
	if p != m.prev {
		m.lastMove, m.lastInput = t, t
		if m.action == sleep {
			m.action = idle
		}
		if !m.down && m.action == idle {
			a.shake(p, t)
		}
		m.prev = p
	}
	if !m.down && m.action == idle && t-m.lastInput >= 12500 {
		a.play(sleep, t)
	}
	f := speeds[a.opt.Speed]
	if m.down {
		f = 36
	}
	m.x, m.vx = spring(m.x, m.vx, gx, dt, f)
	m.y, m.vy = spring(m.y, m.vy, gy, dt, f)
	speed := math.Hypot(m.vx, m.vy)
	target := 0.0
	if speed > 34 {
		target = math.Atan2(m.vx, m.vy)
	}
	d := target - m.yaw
	m.yaw += math.Atan2(math.Sin(d), math.Cos(d)) * (1 - math.Exp(-dt*15))
	m.gait = math.Mod(m.gait+dt*(1.25+clamp(speed/850, 0, 1.25)), 1)
}
