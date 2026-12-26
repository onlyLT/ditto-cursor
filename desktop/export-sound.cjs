'use strict';

// Render the existing Web Audio events once at build time. The desktop app
// plays the resulting short PCM files and needs no browser or audio packages.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const output = path.join(__dirname, 'assets', 'sounds');
const script = new vm.Script(fs.readFileSync(path.join(__dirname, '../dist/feedback.js'), 'utf8'));
const sampleRate = 24000;
const names = 'tap copy bubble morph hold drag spin dizzy sleep ui'.split(' ');

// Read the envelope and pitch curves scheduled by feedback.play directly,
// keeping the .js file as the sole definition of the sound effects.
function parameter() {
  const events = [];
  let index = 0;
  return {
    value: 1,
    setValueAtTime(v, t) { events.push({ v, t }); },
    linearRampToValueAtTime(v, t) { events.push({ v, t, ramp: 'linear' }); },
    exponentialRampToValueAtTime(v, t) { events.push({ v, t, ramp: 'exp' }); },
    at(time) {
      if (!events.length) return this.value;
      while (events[index + 1]?.t <= time) index++;
      const from = events[index], to = events[index + 1];
      if (!to?.ramp || time <= from.t) return from.v;
      const f = (time - from.t) / (to.t - from.t);
      return to.ramp === 'exp' ? from.v * (to.v / from.v) ** f : from.v + f * (to.v - from.v);
    }
  };
}

function render(name) {
  const voices = [];
  class AudioContext {
    currentTime = 0;
    state = 'running';
    createGain() {
      return { gain: parameter(), connect(next) { this.next = next; } };
    }
    createOscillator() {
      return {
        frequency: parameter(),
        connect(env) { this.env = env; },
        start(time) { this.begin = time; voices.push(this); },
        stop(time) { this.end = time; }
      };
    }
  }
  const window = { AudioContext };
  script.runInNewContext({ window });
  window.feedback.unlock();
  window.feedback.play(name);
  assert(voices.length, 'Missing effect: ' + name);
  const duration = Math.max(...voices.map(v => v.end));
  const samples = new Float64Array(Math.round(sampleRate * duration) + 1);
  for (const source of voices) {
    assert(['sine', 'triangle'].includes(source.type));
    let phase = 0;
    const start = Math.round(source.begin * sampleRate), stop = Math.round(source.end * sampleRate);
    for (let i = start; i < stop; i++) {
      const t = i / sampleRate;
      const sine = Math.sin(phase);
      const wave = source.type === 'triangle' ? Math.asin(sine) * 2 / Math.PI : sine;
      samples[i] += wave * source.env.gain.at(t) * source.env.next.gain.at(t);
      phase += 2 * Math.PI * source.frequency.at(t + .5 / sampleRate) / sampleRate;
    }
  }
  return samples;
}

function encode(samples) {
  const size = samples.length * 2;
  const wav = Buffer.alloc(44 + size);
  wav.write('RIFF');
  wav.writeUInt32LE(36 + size, 4);
  wav.write('WAVEfmt ', 8);
  wav.writeUInt32LE(16, 16);
  wav.writeUInt16LE(1, 20); // PCM
  wav.writeUInt16LE(1, 22); // Mono
  wav.writeUInt32LE(sampleRate, 24);
  wav.writeUInt32LE(2 * sampleRate, 28);
  wav.writeUInt16LE(2, 32);
  wav.writeUInt16LE(16, 34);
  wav.write('data', 36);
  wav.writeUInt32LE(size, 40);
  const peak = samples.reduce((p, v) => Math.max(p, Math.abs(v)), 0);
  assert(Number.isFinite(peak) && peak > .001);
  const gain = Math.min(1, .09 / peak);
  samples.forEach((v, i) => wav.writeInt16LE(Math.round(32767 * v * gain), 44 + i * 2));
  assert.equal(wav.readInt16LE(44), 0);
  assert.equal(wav.readInt16LE(wav.length - 2), 0);
  return wav;
}

fs.mkdirSync(output, { recursive: true });
for (const name of names) {
  const wav = encode(render(name));
  fs.writeFileSync(path.join(output, name + '.wav'), wav);
  console.log(name, Math.round((wav.length - 44) / 2 / sampleRate * 1000), 'ms');
}
