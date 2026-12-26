// Coordinates and sizes are in Clutter stage units. Times are monotonic ms.
// Keep the eight-column sticker layout in sync with mini/app.js.
const duration = {tap: 620, copy: 1320, bubble: 1520, spin: 810, dizzy: 1480, morph: 720};
const rows = {tap: 1, copy: 2, bubble: 3, spin: 4, dizzy: 5};
const clamp = (v, min, max) => Math.max(min, Math.min(v, max));
const distance = (a, b) => Math.hypot(a.x - b.x, a.y - b.y);
const smooth = t => {
    t = clamp(t, 0, 1);
    return t * t * (3 - 2 * t);
};

// Analytic critically damped spring. Never integrate a long suspension gap.
function spring(value, velocity, goal, dt, speed) {
    const gap = value - goal;
    const v = velocity + speed * gap;
    const decay = Math.exp(-speed * dt);
    return [goal + (gap + v * dt) * decay, (velocity - v * speed * dt) * decay];
}

export class Motion {
    constructor(form = 0) {
        this.form = form;
        this.action = 'idle';
        this.start = 0;
        this.doubleClick = true;
        this.size = 36;
        this.speed = 21;
        this.clearPointer();
    }

    clearPointer() {
        this.prev = this.press = this.tap = this.turn = null;
        this.angle = this.vx = this.vy = 0;
        this.action = 'idle';
    }

    _play(action, now) {
        this.action = action;
        this.start = this.lastInput = now;
    }

    choose(id, now) {
        if (id < 0) {
            id = Math.floor(Math.random() * 9);
            if (id >= this.form)
                id++;
        }
        this.press = this.tap = null;
        this.old = this.form;
        this.form = id;
        this._play(id === this.old ? 'tap' : 'morph', now);
    }

    spin(now, reverse) {
        if (this.press || (this.action === 'spin' && now - this.start < 390))
            return;
        this.tap = null;
        this.reverse = reverse;
        this._play('spin', now);
    }

    _shake(p, scale) {
        const turn = this.turn;
        if (!turn || p.t - turn.t > 235 || p.t - turn.begin > 740) {
            this.turn = {...p, dx: 0, dy: 0, count: 0, travel: 0, begin: p.t};
            return;
        }
        const step = distance(p, turn);
        if (step < 19 * scale)
            return;
        const dx = p.x - turn.x;
        const dy = p.y - turn.y;
        const reversed = dx * turn.dx + dy * turn.dy < -0.62 * step * Math.hypot(turn.dx, turn.dy);
        const count = turn.count + Number(reversed);
        const travel = turn.travel + step;
        this.turn = {...p, dx, dy, count, travel, begin: turn.begin};
        if (count >= 3 && travel > 250 * scale) {
            this.turn = null;
            this._play('dizzy', p.t);
        }
    }

    // Only three pointer buttons reach the state machine. No keyboard state.
    _input(p, scale) {
        const prev = this.prev;
        const moved = p.x !== prev.x || p.y !== prev.y;
        const down = p.buttons & ~prev.buttons;
        if (moved || p.buttons !== prev.buttons) {
            this.lastInput = p.t;
            if (this.action === 'sleep')
                this._play('idle', p.t);
        }
        if (down & 1) {
            this.press = p;
            this._play('idle', p.t);
        }
        if (this.press) {
            const dragged = this.action === 'drag' || distance(this.press, p) > 7 * scale;
            const held = p.t - this.press.t >= 435;
            if (p.buttons & 1) {
                if (dragged)
                    this.action = 'drag';
                else if (held)
                    this.action = 'hold';
                return;
            }
            this.press = null;
            if (!dragged && !held && this.doubleClick && this.tap &&
                p.t - this.tap.t < 400 && distance(this.tap, p) <= 6 * scale) {
                this.choose(-1, p.t);
            } else {
                this.tap = dragged || held ? null : p;
                this._play('tap', p.t);
            }
        }
        if (down & 6) {
            this.tap = null;
            this._play(down & 4 ? 'copy' : 'bubble', p.t);
        }
        if (this.action === 'idle') {
            if (moved)
                this._shake(p, scale);
            if (p.t - this.lastInput >= 12500)
                this._play('sleep', p.t);
        }
    }

    tick(p, monitor, scale = 1) {
        const {x, y, t} = p;
        const size = this.size * scale;
        const side = Math.min(Math.round(size * 1.63), monitor.width, monitor.height);
        const r = side / 2;
        const right = monitor.x + monitor.width;
        const bottom = monitor.y + monitor.height;
        const dx = 18 * scale + size * 0.58;
        const dy = 13 * scale + size * 0.50;
        const u = smooth((x - right + (dx + r) * 1.9) / ((dx + r) * 1.68));
        const v = smooth((y - bottom + (dy + r) * 2.24) / ((dy + r) * 2.08));
        const tx = clamp(x + (1 - 2 * u) * dx - 8 * scale * Math.sin(Math.PI * v),
            monitor.x + r, right - r);
        const ty = clamp(y + (1 - 2 * v) * dy + 8 * scale * Math.sin(Math.PI * u),
            monitor.y + r, bottom - r);
        if (this.prev && t - this.prev.t > 500)
            this.clearPointer();
        if (!this.prev) {
            this.x = tx;
            this.y = ty;
            this.prev = p;
            this.lastInput = t;
        }
        if (t - this.start >= duration[this.action])
            this.action = 'idle';
        this._input(p, scale);
        const dt = Math.min(0.08, (t - this.prev.t) / 1000);
        this.prev = p;
        if (this.x < monitor.x || this.x >= right || this.y < monitor.y || this.y >= bottom) {
            this.x = tx;
            this.y = ty;
            this.vx = this.vy = 0;
        }
        const speed = this.press ? 36 : this.speed;
        [this.x, this.vx] = spring(this.x, this.vx, tx, dt, speed);
        [this.y, this.vy] = spring(this.y, this.vy, ty, dt, speed);
        const velocity = Math.hypot(this.vx, this.vy) / scale;
        const aim = velocity > 34 ? Math.atan2(this.vx, this.vy) : 0;
        const diff = aim - this.angle;
        this.angle += Math.atan2(Math.sin(diff), Math.cos(diff)) * (1 - Math.exp(-dt * 14));
        const nearness = Math.hypot(this.x - x, this.y - y) / size;
        return {
            ...this._tile(p, velocity),
            side,
            left: Math.round(clamp(this.x - r, monitor.x, right - side)),
            top: Math.round(clamp(this.y - r, monitor.y, bottom - side)),
            opacity: 0.32 + 0.68 * smooth((nearness - 0.32) / 0.56),
        };
    }

    _tile(p, velocity) {
        const {action} = this;
        let form = this.form;
        let row = rows[action] ?? 6;
        let col = 0;
        let mirror = false;
        const phase = clamp((p.t - this.start) / (duration[action] || 1000), 0, 0.999);
        if (row < 6) {
            col = Math.floor(phase * 8);
            mirror = action === 'spin' && this.reverse;
        } else if (action === 'morph') {
            form = phase < 0.5 ? this.old : form;
            col = 4 + Math.floor(phase * 4);
        } else if (action === 'hold') {
            col = 1;
        } else if (action === 'drag') {
            col = 2;
            mirror = p.x < this.press.x;
        } else if (action === 'sleep') {
            col = 3;
        } else {
            row = 0;
            col = ((Math.round(this.angle * 4 / Math.PI) % 8) + 8) % 8;
            if (velocity > 90 && [1, 2, 6, 7].includes(col)) {
                mirror = col > 4;
                row = 7;
                col = Math.floor(p.t / 76) % 8;
            }
        }
        return {form, row, col, mirror};
    }
}
