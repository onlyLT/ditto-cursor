// Short, overlapping pitch sweeps for the jelly's movements. No audio assets.
(() => {
  'use strict';
  // [delay (ms), length (ms), initial Hz, bend Hz, final Hz, gain, wave]
  const sounds = {
    tap:    [[0, 124, 235, 655, 377, .93], [17, 50, 910, 1130, 710, .14]],
    copy:   [[0, 130, 540, 255, 420, .82], [61, 148, 340, 830, 576, .72]],
    bubble: [[0, 170, 175, 294, 890, .9], [108, 95, 598, 1290, 985, .47]],
    morph:  [[0, 238, 181, 675, 433, .74, 'triangle'],
             [54, 240, 495, 1280, 1670, .4], [90, 267, 1634, 2030, 980, .22]],
    hold:   [[0, 224, 440, 216, 106, .9, 'triangle'], [12, 108, 370, 280, 147, .47]],
    drag:   [[0, 175, 141, 275, 547, .89], [6, 157, 220, 439, 600, .27]],
    spin:   [[0, 149, 736, 352, 692, .65], [15, 93, 1089, 817, 582, .19]],
    dizzy:  [[0, 187, 310, 625, 293, .71], [147, 198, 293, 508, 207, .63],
             [290, 176, 207, 337, 128, .55]],
    sleep:  [[0, 435, 237, 318, 148, .46], [25, 360, 239, 322, 142, .24]],
    ui:     [[0, 76, 514, 714, 492, .51]]
  };
  const voices = new Set();
  const last = new Map();
  let ctx, volume, muted = false;

  function unlock() {
    const Audio = window.AudioContext || window.webkitAudioContext;
    if (!Audio) return;
    try {
      if (!ctx || ctx.state === 'closed') {
        ctx = new Audio();
        volume = ctx.createGain();
        volume.gain.value = muted ? 0 : .075;
        volume.connect(ctx.destination);
        last.clear();
        voices.clear();
      }
      if (ctx.state !== 'running') ctx.resume().catch(() => {});
    } catch { /* The page also works without audio permission. */ }
  }

  function mute(value) {
    muted = !!value;
    if (!volume || ctx.state === 'closed') return;
    volume.gain.setTargetAtTime(muted ? 0 : .075, ctx.currentTime, .004);
    if (muted) {
      for (const source of voices) source.stop(ctx.currentTime + .02);
      last.clear();
    }
  }

  function play(name) {
    if (muted || !volume || !Object.prototype.hasOwnProperty.call(sounds, name)) return;
    if (ctx.state !== 'running' && ctx.currentTime > 0) return;
    const now = ctx.currentTime;
    const gap = name === 'spin' ? .12 : name === 'dizzy' ? .42 : .055;
    if (now - last.get(name) < gap) return;
    last.set(name, now);
    for (const [delay, length, low, bend, end, level, wave = 'sine'] of sounds[name]) {
      if (voices.size >= 7) break;
      const source = ctx.createOscillator(), env = ctx.createGain();
      const t = now + delay / 1000, d = length / 1000;
      source.type = wave;
      source.frequency.setValueAtTime(low, t);
      source.frequency.exponentialRampToValueAtTime(bend, t + d * .4);
      source.frequency.exponentialRampToValueAtTime(end, t + d);
      env.gain.setValueAtTime(0, t);
      env.gain.linearRampToValueAtTime(level, t + d * .1);
      env.gain.linearRampToValueAtTime(level * .6, t + d * .45);
      env.gain.exponentialRampToValueAtTime(.0001, t + d);
      source.connect(env);
      env.connect(volume);
      voices.add(source);
      source.onended = () => {
        voices.delete(source);
        source.disconnect();
        env.disconnect();
      };
      source.start(t);
      source.stop(t + d);
    }
  }
  window.feedback = { unlock, play, mute };
})();

