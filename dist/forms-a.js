// Each pose is built from discrete pixel layers, with the face left to the shared animator.
(() => {
  const ink = '#38234e';
  const yellow = {
    k: ink, x: '#53364d', X: '#735169', w: '#ffffcf', l: '#fff787',
    b: '#ffdc41', s: '#ffad34', d: '#de7731', r: '#ff5448',
    R: '#df3f45', p: '#ff9580', a: '#9d4f40'
  };
  const brown = {
    k: ink, x: '#703d44', X: '#532f42', w: '#fff8d7', l: '#f8ba72',
    b: '#dc8646', s: '#b55b36', d: '#924538', f: '#ffdf9e', F: '#e8a267'
  };
  const pink = {
    k: ink, x: '#7b424f', X: '#542f47', w: '#fff4f6',
    l: '#ffdeea', b: '#ffb2d2', s: '#f08cb1', d: '#ce608e', r: '#f67ca0'
  };

  // Layer anchors are at the first pixel of the first row. Negative direction mirrors a limb.
  function layer(grid, colors, x, y, rows, dx = 1) {
    rows.forEach((row, j) => {
      for (let i = 0; i < row.length; i++) {
        if (row[i] === '.') continue;
        grid[y + j + 17][x + i * dx + 19] = colors[row[i]];
      }
    });
  }

  // A half-row ends on the vertical centre line. The far side has cooler edge shading.
  function body(grid, colors, y, rows) {
    const far = {...colors, w: colors.l};
    rows.forEach((row, j) => {
      layer(grid, colors, 1 - row.length, y + j, [row]);
      const other = row.slice(0, -1).replace(/^kl/, 'kb');
      layer(grid, far, row.length - 1, y + j, [other], -1);
    });
  }

  const pikachuEar = [
    'kk', 'kXkk', 'kxxxk', '.kxxlk', '.kxlwbk', '..klwbbk',
    '...klbbbk', '...klbbsk', '....kbbssk', '.....kbssk', '......ksk'
  ];
  const bolt = [
    '.........kk', '........klk', '.......klbk', '......klbbk', '.....klbbbk',
    '....klbbbbk', '...klbbbbsk', '..klbbbsssk', '...kbbbsssk',
    '....kbbssk', '.....kbkk', '....kbbk', '...kbbssk', '..kxbbsk',
    '.kaxksk', 'kaaxkk', 'kaxk', 'kxk', 'kk'
  ];
  const wavingPaw = [
    '..kk.k', '.klwklk', 'klwwllbk', 'klbbbbbb', '.klbbbbbb', '.kbbbbbbs',
    '..kbbbbs', '...kbbss', '....kss', '.....kk'
  ];
  function pikachu(grid, wave) {
    layer(grid, yellow, 8, -8 + wave, bolt);
    for (const side of [-1, 1]) {
      layer(grid, yellow, side * 13, -16 + wave * side, pikachuEar, -side);
    }
    body(grid, yellow, -10, [
      'kkkkk', 'kllllll', 'klwlllll', 'klwbbbbbb', 'klbbbbbbb', 'klbbbbbbbb',
      'klbbbbbbbb', 'klbbbbbbbbb', 'kprrbbbbbbb', 'kprrbbbbbbb', 'kRrrbbbbbbb',
      'kRRbbbbbbb', 'ksbbbbbbbl', 'kbbbbblll', 'kbbbbllll', 'kbbblllll',
      'klbbblllll', 'klbbbbllll', 'klbbbbblll', 'klbbbbbbbb', 'kbbbbbbbbb',
      'klbbbbbbbb', 'klbbsbbbbss', 'ksdsdskkkkk', 'kkkkkk.....'
    ]);
    for (const side of [-1, 1]) {
      layer(grid, yellow, side * 15, -1 + wave * side, wavingPaw, -side);
    }
  }

  const longEar = [
    '..........kk', '........kkbk', '......kklssk', '....kklbxxsk',
    '...klbbXXXsk', '..klbxXXXsk', '.klbxXXXXsk', '.klbxXXXsk',
    'klbxXXxsk', 'klbxxssk', 'kbbsssk', 'kbbsk', '.ksk'
  ];
  const brushTail = [
    '.........k', '........kwk', '......kkwwk', '....kkwwwfk',
    '..kkwwwwwfk', '.kwwwwwffFk', 'kwfffbffbFk', 'kffbfbfbbbk', 'kfbbsbbbbbk',
    '.kbsbbbbbsk', '.ksbbbbbbsk', '.ksbbbbbssk', '..kbbbbssk', '...kbsssdk',
    '..kbsssdk', '.kbsssdk', 'kssddkk', 'kkkkk'
  ];
  function eevee(grid, wave) {
    layer(grid, brown, 8, -5 + wave, brushTail);
    body(grid, brown, 7, [
      'ksssss', 'kbsssss', 'kbbssss', 'kbbssds', 'klbbssk', 'klbbsskk',
      'kbsbsdkk', 'kkkkkk..'
    ]);
    body(grid, brown, 1, [
      'kkkkkkkkk', 'kwwwwwwwww', 'kwwwwwwwwww', 'kwwwwwwwwwww', 'kwwwwwwwwwww',
      'kwfwwwwwwwww', 'kfwffwfffff', 'kffwwwwwwwww', 'kkffwwwwwwww', 'kkffwwwwwff',
      'kkffwwwf', 'kkfff', 'kkk'
    ]);
    for (const side of [-1, 1]) {
      layer(grid, brown, side * 3, -16 + wave * side, longEar, side);
    }
    body(grid, brown, -10, [
      '.k.', 'kkkk', 'klblbb', 'kllbbbbb', 'klbbbbbbb', 'klbbbbbbbb', 'klbbbbbbbb',
      'kbbbbbbbbbb', 'kbbbbbbbbbb', 'kbbbbbbbbbb', 'kbbbbbbbbbb', 'kbbbbbbbbbb',
      'ksbbbbbbbbb', 'ksbbbbbbbb', 'kssbbbbbb', 'kkssssss', 'kkkkkk'
    ]);
  }

  const puffEar = [
    '.kkkkkk', 'klwwlllkk', 'klwbbbbbbk', 'klbXXxxbbk', 'klbXXXxxsk',
    'klbXXXxsk', 'klbXXxsk', '.kbbxsk', '.ksbsk', '..ksk'
  ];
  const curl = [
    '....kkkkkk', '..kkwwlllbkk', '.klwwlllbbbbk', '.klwlbbbbbbbbk',
    'klwlbbbbbbbbbb', 'kllbbbdkkdbbbb', 'klbbbdkbbkdbbb', 'klbbbdblbbkbbb',
    '.kbbbbbbbbkbb', '.ksbbbbbbdkbb', '..ksbbbbdkbb', '...kkssdkbb', '.....kkkbb'
  ];
  const foot = ['..kkkkk', '.kllbbsk', 'klbbbbsk', 'kssbssk', '.kkkkk'];
  function jiggly(grid, wave) {
    for (const side of [-1, 1]) {
      layer(grid, pink, side * 12, 10, foot, -side);
      layer(grid, pink, side * 15, -14 + wave * side, puffEar, -side);
    }
    body(grid, pink, -12, [
      'kkkkkk', 'klllllll', 'kllbbbbbbb', 'klbbbbbbbbb', 'klbbbbbbbbbb', 'klbbbbbbbbbbb',
      'klbbbbbbbbbbb', 'klbbbbbbbbbbbb', 'klbbbbbbbbbbbb', 'klbbbbbbbbbbbbb',
      'klbbbbbbbbbbbbb', 'klbbbbbbbbbbbbb', 'kbbbbbbbbbbbbbb', 'kbbbbbbbbbbbbbb',
      'kbbbbbbbbbbbbbb', 'ksbbbbbbbbbbbbb', 'ksbbbbbbbbbbbb', 'ksbbbbbbbbbbbb',
      'kssbbbbbbbbbb', 'kssbbbbbbbbb', 'kssbbbbbbbb', 'kdssbbbbbb', 'kkdssssss',
      'kkdssss', 'kkkkk'
    ]);
    layer(grid, pink, -7, -16 + wave, curl);
    for (const side of [-1, 1]) {
      layer(grid, pink, side * 11, 2 + wave * side, [
        '...d', '...k', 'd..k', '.kk', '.ss'
      ], -side);
      layer(grid, pink, side * 10, 0, ['rrr'], -side);
    }
  }

  // Bake three poses once. Seal exposed edges where the animated layers join,
  // then group adjacent pixels so only a few rectangles per row need drawing.
  function sprite(paint, eyeY) {
    const frames = [-1, 0, 1].map(wave => {
      const grid = Array.from({length: 32}, () => Array(39));
      const runs = [];
      paint(grid, wave);
      grid.forEach((row, y) => {
        for (let x = 0; x < row.length; x++) {
          if (row[x]) continue;
          const neighbors = [row[x - 1], row[x + 1], grid[y - 1]?.[x], grid[y + 1]?.[x]];
          if (neighbors.some(c => c && c !== ink)) row[x] = ink;
        }
        for (let x = 0; x < row.length;) {
          const start = x, fill = row[x++];
          while (x < row.length && fill === row[x]) x++;
          if (fill) runs.push([fill, start - 19, y - 17, x - start]);
        }
      });
      return runs;
    });
    return (ctx, t, mood) => {
      const frame = Math.round(Math.sin(t * 2 * Math.PI)) + 1;
      for (const [fill, x, y, width] of frames[frame]) {
        ctx.fillStyle = fill;
        ctx.fillRect(x, y, width, 1);
      }
      window.dittoFace(ctx, 0, eyeY, mood);
    };
  }
  Object.assign(window.Forms ||= {}, {
    pikachu: sprite(pikachu, -4), eevee: sprite(eevee, -2), jiggly: sprite(jiggly, -2)
  });
})();
