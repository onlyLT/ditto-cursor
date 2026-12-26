// Node 22+. Reuse the playground's pixel functions, with no browser or npm packages.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { crc32, deflateSync } = require('node:zlib');
const out = path.join(__dirname, 'assets');
fs.mkdirSync(out, { recursive: true });

// The web sprites draw integer runs and rotate/resize one transparent layer.
// Pixels are stored as RGBA octets in a little-endian Uint32Array.
const colors = new Map();
function rgba(hex) {
  if (colors.has(hex)) return colors.get(hex);
  assert.match(hex, /^#([a-f0-9]{3}|[a-f0-9]{6}|[a-f0-9]{8})$/i);
  let h = hex.slice(1);
  if (h.length === 3) h = h.replace(/./g, ch => ch + ch);
  const color = Buffer.from(h.padEnd(8, 'f'), 'hex').readUInt32LE();
  colors.set(hex, color);
  return color;
}

class Surface {
  constructor(width, height) {
    this.width = width;
    this.height = height;
    this.x = this.y = this.angle = 0;
    this.stack = [];
    if (width && height) this.clearRect();
  }
  getContext() { this.clearRect(); return this; }
  toDataURL() { return ''; } // No browser cursor needed for export.
  clearRect() {
    if (!this.data) this.data = new Uint32Array(this.width * this.height);
    else this.data.fill(0);
  }
  save() { this.stack.push([this.x, this.y, this.angle, this.fillStyle]); }
  restore() { [this.x, this.y, this.angle, this.fillStyle] = this.stack.pop(); }
  translate(x, y) { this.x += x; this.y += y; }
  rotate(radians) { this.angle += radians; }
  fillRect(x, y, w, h) {
    const color = rgba(this.fillStyle);
    x += this.x;
    y += this.y;
    assert(x >= 0 && x + w <= this.width && y >= 0 && y + h <= this.height);
    for (let row = y; row < y + h; ++row) {
      const offset = row * this.width + x;
      this.data.fill(color, offset, offset + w);
    }
  }
  drawImage(src, x, y, w, h) {
    // Inverse map destination pixel centres to the original canvas.
    const cos = Math.cos(this.angle), sin = Math.sin(this.angle);
    for (let j = 0; j < this.height; ++j) {
      for (let i = 0; i < this.width; ++i) {
        const dx = i + .5 - this.x, dy = j + .5 - this.y;
        const u = Math.floor((dx * cos + dy * sin - x) * src.width / w);
        const v = Math.floor((dy * cos - dx * sin - y) * src.height / h);
        if (u < 0 || u >= src.width || v < 0 || v >= src.height) continue;
        const color = src.data[v * src.width + u];
        if (color >>> 24) this.data[j * this.width + i] = color;
      }
    }
  }
}

const env = vm.createContext({
  document: {
    createElement: () => new Surface(),
    querySelectorAll: () => [],
    querySelector: () => ({ style: {} })
  }
});
env.window = env;
for (const name of ['pixels', 'forms-a', 'forms-b', 'forms-c', 'actors']) {
  const filename = path.join(__dirname, '..', 'dist', name + '.js');
  vm.runInContext(fs.readFileSync(filename, 'utf8'), env, { filename });
}

function chunk(type, data) {
  const buffer = Buffer.alloc(12 + data.length);
  buffer.writeUInt32BE(data.length);
  buffer.write(type, 4, 'ascii');
  data.copy(buffer, 8);
  buffer.writeUInt32BE(crc32(buffer.subarray(4, -4)), buffer.length - 4);
  return buffer;
}

function sheet(name, columns, rows, size, render) {
  const width = columns * size, height = rows * size;
  const stride = 1 + width * 4; // PNG filter byte = 0.
  const image = Buffer.alloc(stride * height);
  for (let row = 0; row < rows; ++row) {
    for (let frame = 0; frame < columns; ++frame) {
      const tile = new Surface(size, size);
      tile.translate(size / 2, size / 2);
      render(tile, row, frame);
      const buf = Buffer.from(tile.data.buffer);
      assert(tile.data.some(px => (px >>> 24) === 255), 'Empty tile');
      for (let j = 0; j < size; ++j) {
        const line = j * size;
        assert(!tile.data[line] && !tile.data[line + size - 1], 'Horizontal clipping');
        if (j === 0 || j === size - 1) {
          assert(!tile.data.subarray(line, line + size).some(Boolean), 'Vertical clipping');
        }
        buf.copy(image, (row * size + j) * stride + 1 + frame * size * 4,
          line * 4, (line + size) * 4);
      }
    }
  }
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width);
  header.writeUInt32BE(height, 4);
  header[8] = 8;
  header[9] = 6;
  const png = Buffer.concat([
    Buffer.from('89504e470d0a1a0a', 'hex'),
    chunk('IHDR', header),
    chunk('IDAT', deflateSync(image, { level: 9 })),
    chunk('IEND', Buffer.alloc(0))
  ]);
  fs.writeFileSync(path.join(out, name), png);
  console.log(name, width + 'x' + height, columns * rows + ' frames');
}

// These indices must match the frame lookup table in the desktop client.
const forms = ['ditto', 'pikachu', 'bulba', 'char', 'squirt', 'eevee', 'jiggly', 'gengar', 'snorlax', 'umbreon'];
const poses = [
  ['move', { still: true }], ['move', { speed: .72, lean: .8 }], ['move', { speed: .72, lean: -.8 }],
  ['tap'], ['copy'], ['bubble'], ['morph'], ['hold'], ['drag', { length: .86, tilt: .25 }],
  ['spin', { dir: 1 }], ['dizzy'], ['sleep']
];
for (const name of forms) assert.equal(typeof env.Forms[name], 'function', name);
// A sleeping pet should not keep all ten decoded animation sets in memory.
forms.forEach((form, i) => {
  sheet('form-' + i + '.png', 24, poses.length, 64, (tile, row, frame) => {
    const [action, options] = poses[row];
    env.Actors.draw(tile, form, action, frame / 24, { ...options, blink: row === 0 && frame === 23 });
  });
});
sheet('previews.png', 1, forms.length, 64, (tile, row) => {
  env.Actors.draw(tile, forms[row], 'move', 0, { still: true });
});
sheet('toys.png', 4, 1, 32, (tile, row, frame) => {
  env.Pixels.stamp(tile, ['berry', 'star', 'cap', 'wing'][frame], 0, 0);
});

// Keep both eyes and the curved smile legible at the smallest tray sizes.
const mini = new Surface(16, 16);
env.Pixels.stamp(mini, [
  '......kkk.......',
  '.....kwppkkk....',
  '..kkkpwpppppk...',
  '.kwpppppppppk...',
  '.kpppkppppkppkk.',
  '.kpppppppppppppk',
  '..kppkppppkpppak',
  '..kpppkkkkpppak.',
  '..kppppppppppak.',
  '.kpppppppppppak.',
  'kpppppppppppppak',
  'kpppappppppaaavk',
  'kvaaaappppaavvvk',
  '.kkkkavvvvakkkk.',
  '.....kkkkkk.....'
], 8, 8, 1, { k: '#38234e', w: '#ffeaff', p: '#d39af2', a: '#b776db', v: '#9656be' });
const large = new Surface(42, 42);
large.translate(21, 21);
env.Forms.ditto(large, .1, 'normal');

function iconDib(n) {
  const pixels = new Surface(n, n);
  pixels.drawImage(n < 32 ? mini : large, 0, 0, n, n);
  const maskStride = Math.ceil(n / 32) * 4;
  const mask = 40 + n * n * 4;
  const dib = Buffer.alloc(mask + maskStride * n);
  dib.writeUInt32LE(40);             // BITMAPINFOHEADER
  dib.writeUInt32LE(n, 4);
  dib.writeUInt32LE(n * 2, 8);       // XOR image + AND mask
  dib.writeUInt16LE(1, 12);
  dib.writeUInt16LE(32, 14);
  dib.writeUInt32LE(n * n * 4, 20);
  for (let j = 0; j < n; j++) {
    for (let i = 0; i < n; i++) {
      const value = pixels.data[(n - 1 - j) * n + i];
      const p = 40 + (j * n + i) * 4;
      dib[p] = value >>> 16;
      dib[p + 1] = value >>> 8;
      dib[p + 2] = value;
      dib[p + 3] = value >>> 24;
      if (value === 0) dib[mask + j * maskStride + (i >> 3)] |= 128 >> (i % 8);
    }
  }
  return dib;
}
const sizes = [16, 20, 24, 32, 40, 48];
const directory = Buffer.alloc(6 + 16 * sizes.length);
directory.writeUInt16LE(1, 2);
directory.writeUInt16LE(sizes.length, 4);
let offset = directory.length;
const icons = sizes.map((n, i) => {
  const data = iconDib(n), entry = 6 + 16 * i;
  directory[entry] = directory[entry + 1] = n;
  directory.writeUInt16LE(1, entry + 4);
  directory.writeUInt16LE(32, entry + 6);
  directory.writeUInt32LE(data.length, entry + 8);
  directory.writeUInt32LE(offset, entry + 12);
  offset += data.length;
  return data;
});
fs.writeFileSync(path.join(out, 'ditto.ico'), Buffer.concat([directory, ...icons]));
console.log('ditto.ico', sizes.join(', '));
