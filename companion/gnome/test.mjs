import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {test} from 'node:test';
import {Motion} from './motion.js';

const screen = {x: 0, y: 0, width: 1920, height: 1080};

function setup() {
    const motion = new Motion();
    const tick = (t, buttons = 0, x = 200, y = 300) =>
        motion.tick({x, y, t, buttons}, screen);
    tick(0);
    return {motion, tick};
}

test('a genuine double click changes species halfway through the morph', () => {
    const {motion, tick} = setup();
    tick(20, 1);
    assert.equal(tick(80).row, 1);
    tick(210, 1);
    const initial = tick(240);
    assert.equal(initial.form, 0);
    assert.equal(initial.col, 4);
    assert.notEqual(motion.form, 0);
    assert.equal(tick(600).form, motion.form);
    assert.equal(tick(960).row, 0);
    motion.doubleClick = false;
    tick(990, 1);
    tick(1010);
    tick(1040, 1);
    assert.equal(tick(1100).row, 1);
});

test('hold, drag, button effects and reversed spin use the sticker atlas', () => {
    const {motion, tick} = setup();
    tick(35, 1);
    assert.equal(tick(480, 1).col, 1);
    const drag = tick(500, 1, 180);
    assert.equal(drag.col, 2);
    assert.equal(drag.mirror, true);
    tick(550);
    tick(590, 1);
    assert.equal(tick(620).row, 1);
    assert.equal(tick(700, 4).row, 2);
    assert.equal(tick(780, 2).row, 3);
    motion.spin(800, true);
    const spin = tick(870);
    assert.equal(spin.row, 4);
    assert.equal(spin.mirror, true);
});

test('quick turns cause dizziness, waiting causes sleep and movement wakes', () => {
    const {motion, tick} = setup();
    for (let n = 1; n <= 5; n++)
        tick(n * 80, 0, n % 2 ? 320 : 200);
    assert.equal(motion.action, 'dizzy');
    for (let t = 500; t < 13500; t += 100)
        tick(t);
    assert.equal(motion.action, 'sleep');
    assert.equal(tick(13510, 0, 201).row, 0);
    assert.equal(motion.action, 'idle');
});

test('no stuck drag or double click on session resume', () => {
    const {motion, tick} = setup();
    tick(40, 1);
    tick(80);
    tick(100, 1);
    motion.clearPointer();
    assert.equal(tick(120).row, 0);
    tick(150, 1);
    assert.equal(tick(1610).row, 0);
    assert.equal(motion.form, 0);
});

test('every form fits the supplied atlas and each monitor at every size', () => {
    const monitors = [screen, {x: -1600, y: 75, width: 1600, height: 900}];
    for (let i = 0; i < 10; i++) {
        const png = readFileSync(new URL(`../../mini/assets/s${i}.png`, import.meta.url));
        assert.equal(png.readUInt32BE(16), 8 * 168);
        assert.equal(png.readUInt32BE(20), 8 * 168);
        const m = new Motion(i);
        for (let n = 0; n < 250; n++) {
            const area = monitors[Math.floor(n / 18) % 2];
            m.size = [26, 36, 48, 64][n % 4];
            const x = area.x + (n % 3 === 0 ? 0 : area.width - 1);
            const y = area.y + (n % 5 === 0 ? 0 : area.height - 1);
            const f = m.tick({x, y, t: n * 16, buttons: 0}, area, n % 2 + 1);
            assert(f.left >= area.x && f.left + f.side <= area.x + area.width);
            assert(f.top >= area.y && f.top + f.side <= area.y + area.height);
            assert(f.row >= 0 && f.row < 8 && f.col >= 0 && f.col < 8);
        }
    }
});
