// A low-resolution, seeded background. Repaint only on resize or time-of-day change.
window.paintLandscape = function paintLandscape(canvas, night = false) {
  const w = canvas.clientWidth, h = canvas.clientHeight;
  if (!w || !h) return;
  const unit = Math.max(1, Math.min(h / 270, Math.max(h / 342, w / 330)));
  const W = canvas.width = Math.round(w / unit);
  const H = canvas.height = Math.round(h / unit);
  const ctx = canvas.getContext('2d');
  canvas.style.imageRendering = 'pixelated';

  const { round, floor, min, max, sin, cos, sqrt, abs } = Math;
  const X = x => round(x * W), Y = y => round(y * H);
  const narrow = min(1, W / 360);
  let seed = 32455;
  function random() {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    return seed / 4294967296;
  }
  const roll = (a, b) => a + floor(random() * (b - a + 1));
  let ink;
  function rect(x, y, width, height, c) {
    if (c !== ink) ctx.fillStyle = ink = c;
    ctx.fillRect(round(x), round(y), round(width), round(height));
  }
  function oval(x, y, a, b, c) {
    for (let i = -floor(b); i <= b; i++) {
      const r = round(a * sqrt(1 - (i / (b + .35)) ** 2));
      rect(x - r, y + i, r * 2 + 1, 1, c);
    }
  }
  const palette = (light, dark) => (night ? dark : light).split(' ').map(c => '#' + c);

  // Soft, uninterrupted sky behind the play area.
  const sky = palette('c0d3ff d5ddff eee2ff ffe7e9', '393570 514986 8461a5 e79eaf');
  const skyGradient = ctx.createLinearGradient(0, 0, 0, Y(.74));
  sky.forEach((c, i) => skyGradient.addColorStop([0, .36, .74, 1][i], c));
  rect(0, 0, W, H, skyGradient);
  if (night) {
    for (let i = 0; i < W / 3; i++) {
      const x = roll(0, W), y = roll(0, Y(.65));
      if (i % 12 === 0) {
        rect(x - 1, y, 3, 1, '#e8c7fc');
        rect(x, y - 2, 1, 5, '#e8c7fc');
      }
      rect(x, y, 1, 1, ['#ffe7be', '#aa91d3', '#887aba'][i % 3]);
    }
    const r = round(12 * (.7 + .3 * narrow));
    for (let y = -r; y <= r; y++) {
      const a = round(sqrt((r + .35) ** 2 - y * y));
      const b = round(sqrt(max(0, r ** 2 - (y + 3) ** 2)));
      const size = min(a * 2 + 1, a - b + 7);
      if (size < 1) continue;
      rect(X(.73) - a, Y(.2) + y, size, 1, '#ffedb5');
      rect(X(.73) - a, Y(.2) + y, 1, 1, '#fff9da');
    }
  }

  // Each cloud has a hand-authored silhouette, a scalloped underside and wisps.
  const mist = palette('fffefd f7eefe e6e4fc', 'b4a2d5 9383bd 7668a7');
  function cloud(x, y, scale, side) {
    const s = scale * (.36 + .64 * narrow);
    const lobes = side > 0 ?
      [[-33, 1, 7, 4], [-24, 3, 7, 7], [-14, 5, 7, 8], [-4, 10, 11, 11],
       [9, 4, 9, 8], [17, 2, 6, 5], [24, 3, 6, 5], [33, 0, 6, 3]] :
      [[-31, 0, 9, 4], [-21, 5, 8, 7], [-11, 7, 6, 6], [0, 10, 11, 10],
       [12, 6, 7, 8], [23, 2, 8, 6], [33, 0, 6, 4]];
    for (let i = -floor(40 * s); i <= 39 * s; i++) {
      let top = 0, shade = 0;
      for (const [cx, cy, rx, ry] of lobes) {
        const t = (i / s - cx) / rx;
        if (abs(t) > 1) continue;
        top = max(top, cy + ry * sqrt(1 - t * t));
        shade = max(shade, cy - 2 + ry * (.45 - t * t - t * .61));
      }
      const dx = X(x) + i * side;
      const light = round(top * s);
      rect(dx, Y(y) - light, 1, light + 1, mist[0]);
      const mid = round(shade * s);
      rect(dx, Y(y) - mid, 1, mid + 1, mist[1]);
      const low = round(max(0, shade - 4 + 3 * sin(i / s * .24)) * .6 * s);
      rect(dx, Y(y) - low, 1, low + 1, mist[2]);
    }
    for (const [dx, dy, width, height, tone] of [
      [-46, -1, 12, 2, 0], [-54, 1, 5, 1, 0], [-25, 1, 52, 1, 2],
      [-10, 2, 25, 1, 2], [35, 0, 9, 1, 0], [47, 0, 3, 1, 0],
      [-35, 4, 13, 1, 1], [16, 5, 17, 1, 1]
    ]) {
      rect(X(x) + (dx + (side < 0 ? width : 0)) * side * s, Y(y) + round(dy * s),
        width * s, max(1, height * s), mist[tone]);
    }
  }
  cloud(.107, .265, 1.22, 1);
  cloud(.235, .447, .53, -1);
  cloud(.882, .34, 1.13, -1);
  cloud(.995, .184, .65, 1);
  cloud(.026, .47, .84, -1);
  cloud(.78, .514, .46, 1);

  // Hills are sampled along splines, with little stepped ridges on sunlit slopes.
  function contour(keys, ripple) {
    let k = 1;
    return Array.from({ length: W }, (_, x) => {
      const f = x / W;
      while (keys[k][0] < f) k++;
      const [u, v] = keys[k - 1], [a, b] = keys[k];
      const t = (f - u) / (a - u);
      return Y(v + (b - v) * (.5 - .5 * cos(t * Math.PI))) +
        round((sin(x * .27) + .6 * sin(.54 * x) + sin(x * .13)) * ripple);
    });
  }
  function ridge(keys, colors) {
    const line = contour(keys.map(([x,y]) => [x, .7 - (.7 - y) * (.63 + narrow * .37)]), .65);
    line.forEach((y, x) => {
      const depth = max(0, line[max(0, x - 10)] - y + 5 + round(sin(x * .35)));
      rect(x, y, 1, H - y, colors[1]);
      if (depth > 1) rect(x, y, 1, depth, colors[0]);
      if (depth > 6) rect(x, y + depth + 2, 1, 2, colors[0]);
    });
  }
  ridge([[0,.594],[.12,.536],[.198,.62],[.284,.596],[.416,.67],[.494,.643],
    [.592,.674],[.735,.565],[.805,.62],[.93,.516],[1,.582]],
    palette('dcd4fb d2cdf8', 'a57cb1 926ca9'));
  ridge([[0,.638],[.175,.59],[.296,.68],[.342,.665],[.45,.713],[.541,.695],
    [.64,.706],[.762,.622],[.79,.636],[.87,.574],[1,.615]],
    palette('bfbff0 b5b9ed', '8066a1 735c9d'));

  // Distant tree lines, fading toward the mouth of the valley.
  function woods(base, height, size, c) {
    for (let x = -size; x < W + size;) {
      const edge = abs(2 * x / W - 1);
      const y = Y(base - height * edge * edge * (.5 + .5 * narrow)) + round(sin(x / 13) * 1.5 + cos(x / 7));
      const r = roll(size - 1, size + 1), top = y - roll(0, size);
      rect(x - r, top, 2 * r + 1, H - top, c[0]);
      oval(x, top, r, r + 1, c[0]);
      oval(x - 1, top - 2, r - 1, r - 2, c[1]);
      if (size === 3 && random() < .5) {
        const height = roll(5, 12);
        for (let j = 0; j < height; j++) {
          const span = floor(j * .35);
          rect(x - span, top + j - height, span * 2 + 1, 1, c[0]);
        }
      } else {
        for (let j = 0; j < r; j++) {
          const sx = x + roll(-r + 1, r - 1), sy = top + roll(-r, 1);
          rect(sx, sy, 2, 1, c[j % 3]);
          rect(sx + 1, sy - 1, 2, 1, c[j % 3]);
        }
      }
      x += r + roll(0, size - 1);
    }
  }
  seed = 253;
  woods(.735, .12, 3, palette('9baeda a6b9e4 a0b7df', '635795 75639e 665c95'));
  woods(.76, .146, 5, palette('85becb 95ced7 9fd7da', '514781 635590 6d619b'));
  woods(.798, .157, 7, palette('79b7bb 87cccc 9bd9cc', '413e75 514f87 5c5f90'));

  // Layered leaf clusters with light on their upper-left faces.
  const foliage = palette('489596 54ae9a 6ac6a3 89dbab b6edaf', '292d61 343d77 41568a 52739a 7198b0');
  const bush = palette('378a84 49a487 64bd8c 88d891 baf099', '22265a 30366b 3b4b77 4b688e 6390a0');
  function leaves(cx, cy, radius, c) {
    const r = round(radius);
    const lobes = [[cx, cy, r]];
    for (let j = 0; j < 13; j++) {
      const a = j * 2 * Math.PI / 13;
      lobes.push([cx + round(.83 * r * cos(a)), cy + round(.76 * r * sin(a)), roll(round(.22 * r), round(.39 * r))]);
    }
    for (const [x, y, a] of lobes) oval(x, y, a, a * .89, c[0]);
    for (const [x, y, a] of lobes) {
      const shift = round((y - cy) / r);
      oval(x - 1, y - 1, a - .5, a * .8, c[2 - shift]);
      oval(x - round(.21 * a), y - round(.47 * a), a * .68, a * .39, c[3 - shift]);
    }
    for (let i = 0; i < r * .95; i++) {
      const a = random() * Math.PI * 2, d = r * sqrt(random());
      const x = cx + round(d * cos(a)), y = cy + round(.82 * d * sin(a));
      const tone = round(2.2 - (y - cy) / r * 1.6);
      const shade = c[tone], glint = c[min(4, tone + 1)];
      rect(x - 2, y, 5, 2, shade);
      rect(x - 1, y - 1, 3, 1, shade);
      rect(x - 3, y - 1, 2, 1, glint);
      rect(x + 1, y - 2, 2, 1, glint);
      rect(x, y - 1, 2, 1, glint);
    }
  }
  const bark = palette('756486 996f87 b48288', '30295a 433266 564174');
  function tree(side, x, y, size) {
    const s = size * (.33 + .67 * narrow);
    function branch(x0, y0, x1, y1, width) {
      for (let j = y0; j >= y1; j--) {
        const a = (j - y0) / (y1 - y0);
        const dx = x + side * s * (x0 + a * (x1 - x0));
        const radius = round(width * s * (1 - .42 * a));
        rect(dx - radius, y + s * j, 2 * radius + 1, 2, bark[0]);
        rect(dx - radius, y + s * j, radius * 1.2, 2, bark[1]);
        rect(dx - radius, y + s * j, radius * .4, 2, bark[2]);
      }
    }
    branch(0, 0, 1, -55, 9);
    branch(3, -12, 27, -42, 5);
    branch(-4, -9, -19, -36, 6);
    for (const [u, v, r] of [[-19,-39,17],[6,-42,18],[25,-44,13],[-11,-55,19],[11,-57,16],[-3,-68,14]]) {
      leaves(round(x + u * s * side), round(y + v * s), r * s, foliage);
    }
  }
  tree(1, X(.026), Y(.796), 1.04);
  tree(-1, X(.991), Y(.795), .95);
  for (const side of [1,-1]) {
    const x = side === 1 ? 0 : W;
    const s = .25 + .75 * narrow;
    leaves(x + side * X(.128), Y(.773), 13 * s, foliage);
    leaves(x + side * X(.091), Y(.763), 16 * s, foliage);
    leaves(x + side * X(.048), Y(.795), 14 * s, bush);
    leaves(x, Y(.793), 21 * s, bush);
  }

  // The ground flattens toward the horizon. Grass tufts widen toward the viewer.
  const grass = palette('d5efa5 b5e898 9ade93 7bd189 60bd85 4ca983', '8886ac 656a99 50588b 424d80 323a6d 242e5d');
  const lawn = contour([[0,.812],[.19,.785],[.38,.773],[.6,.77],[.81,.785],[1,.827]], .28);
  lawn.forEach((y, x) => {
    rect(x, y, 1, H - y, grass[0]);
    for (let i = 1; i < 5; i++) {
      const level = y + i * i * 3 + round(sin(x / 17 + i) * 2 + sin(x / 6) + random() * 2);
      rect(x, level, 1, H - level, grass[i]);
    }
  });
  for (let i = 0; i < W * 1.3; i++) {
    const x = roll(0, W - 1), y = roll(lawn[x], H);
    const t = min(4, floor(sqrt((y - lawn[x]) / 3)));
    const c = grass[t + (random() < .54 ? 1 : -1)] || grass[1];
    rect(x, y, roll(2, 6), 1, c);
    if (random() < .4) {
      rect(x + 2, y - 1, 2, 2, c);
      rect(x + 4, y - 2, 1, 2, c);
      rect(x, y - 1, 1, 1, c);
    }
  }
  const flowers = palette('fffbed ffc64b ffa6ce e879ac fff690 f99e59', 'a4afec ffe2a7 e194cc a56cbe e9ca90 bf7e8c');
  function flower(x, y, n) {
    rect(x, y, 1, 6, grass[5]);
    rect(x - 2, y + 2, 2, 2, grass[5]);
    rect(x + 1, y + 3, 2, 1, grass[5]);
    rect(x - 1, y - 2, 3, 5, flowers[n]);
    rect(x - 2, y - 1, 5, 3, flowers[n]);
    rect(x - 1, y + 2, 3, 1, flowers[n + 1]);
    rect(x, y, 1, 1, flowers[n + 1]);
  }
  for (let i = 0; i < W * .45; i++) {
    const x = roll(0, W - 1), y = roll(lawn[x] + 1, H);
    rect(x, y, 2, 1, flowers[roll(0, 2) * 2]);
  }
  for (const side of [1,-1]) {
    const start = side === 1 ? 0 : W;
    for (const [x, y, n] of [[.02,.797,2],[.045,.828,0],[.084,.818,4],[.07,.847,2],
      [.022,.911,0],[.042,.942,4],[.006,.971,2],[.065,.991,0]]) {
      flower(start + side * X(x), Y(y) + roll(-2, 2), n);
    }
  }
};
