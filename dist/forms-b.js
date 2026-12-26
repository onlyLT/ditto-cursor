// Three front-facing disguises. Rows are centered on the anchor pixel.
(() => {
  const colors = {
    '#':'#38234e', w:'#fffcdf',
    L:'#daff90', l:'#92e254', g:'#48b764', G:'#288561', q:'#205569',
    I:'#d2ffed', i:'#8ff4cd', m:'#5cdcb7', s:'#3db8ae', S:'#39829a', d:'#266080',
    o:'#ffad59', O:'#f67a41', r:'#d34a43', R:'#973348', h:'#ffdc86',
    f:'#ff413e', F:'#ff7f24', y:'#ffdb3d',
    b:'#9deefa', a:'#69d7f1', B:'#43accf', D:'#406eac',
    u:'#fff6ad', c:'#ffdb7e', C:'#efae55', v:'#ad603f', V:'#854759'
  };

  function paint(ctx, x, y, rows) {
    for (const line of rows) {
      const left = x - (line.length >> 1);
      for (let i = 0; i < line.length; ++i) {
        if (line[i] === '.') continue;
        ctx.fillStyle = colors[line[i]];
        ctx.fillRect(left + i, y, 1, 1);
      }
      y++;
    }
  }

  function bulba(ctx, t, mood) {
    const lift = t < .4 ? -1 : 0;
    paint(ctx, 0, lift - 16, [
      '##..##',
      '##l##lg##',
      '##lLl#gLlg##',
      '##glLll#glllgG##',
      '##lglLllll#glggggG##',
      '#Llgllllll#ggggggGG#',
      '#Lllggllllg#gggggGGG#',
      '#lllgGggggg#ggggGGGG#',
      '#lllggGgggG#gggGGGGGG#',
      '#llggGGgggG#GGGGGGGGGG#',
      '#llggGGGGGGGGGGGGGGGGG#',
      '#gggGGGGGGGGGGGGGGGGGGG#',
      '#gggGGGGGGGGGGGGGGGGGGG#',
      '#gggGGGGGGGGGGGGGGGGGGG#',
      '#gggGGGGGGGGGGGGGGGGGGG#',
      '#GGGGGGGGGGGGGGGGGGGGG#',
      '#####################'
    ]);
    paint(ctx, 0, 0, [
      '#######################',
      '##immmmmmmmmmmmmmmmmmmmms##',
      '#imsSSSSSSSSSSSSSSSSSSSSSss#',
      '#immmssssssssssssssssssssssS#',
      '#immmsSSssssssssssssssSSsssS#',
      '#mssssssssssssssssssssssssSS#',
      '#mssSsssSsssmmmmmmmssssSSssS#',
      '#ssS#sssSssmmmmmmmmmsssS#ssS#',
      '#ssS#smsSssmmmmmmmmmsssS#ssS#',
      '#SS##mmsSssmmmmmmmmmsssS##SS#',
      '#www#smsSssssssssssssssS#www#',
      '####.####SSSSSSSSSSS####.####',
      '#############'
    ]);
    for (const side of [-1, 1]) {
      paint(ctx, 9 * side, 3, [
        '#####',
        '##immms#',
        '#immmsms#',
        '#msddsms#',
        '#msddsms#',
        '#msSSmss#',
        '#smmmssS#',
        '#sssmssS#',
        '#sssssSS#',
        '#SSSSSSS#',
        '#w#w#w#',
        '#####'
      ]);
    }
    paint(ctx, 0, -11 + lift, [
      '#########',
      '####.##iiimmmmss##.####',
      '#iii#iimmmmmssmmmmsm#ims#',
      '#iiimmiiimqddddqmmmmmsms#',
      '#immmiiiimqdddsqmmmmmsms#',
      '#mmiimmmmqdddsqmmmmmmsms#',
      '#miimmssmmqddqmmdssmmmms#',
      '#mmmimmssmmmqqmmsssmmmms#',
      '#mmmmmmmmmmmmmmmmmmmmmmmms#',
      '#mmmmmmmmmmmmmmmmmmmmmmmms#',
      '#mmmmmmmmmmmmmmmmmmmmmmmms#',
      '#mmmmmmmmmmmmmmmmmmmmmmmss#',
      '#smmmmmmmmmmmmmmmmmmmmmssS#',
      '#smmmmmmmmmmmmmmmmmmmssS#',
      '#ssmmmmmmmmmmmmmmmmssS#',
      '##ssmmmmmmmmmmmssSS##',
      '###sssssssssssSS###',
      '#############'
    ]);
    window.dittoFace(ctx, 0, -3 + lift, mood);
  }

  function char(ctx, t, mood) {
    const lift = t < .35 ? -1 : 0;
    const flame = Math.floor(t * 4) % 2;
    paint(ctx, 10, 0, [
      '.........##',
      '.........##',
      '........#o#',
      '.......#oo#',
      '......#ooO#',
      '.....#ooO#.',
      '...##ooOC#.',
      '.##oooOC#..',
      '#oooOOu#...',
      '#OOOuu#....',
      '#Ouu##.....',
      '####.......'
    ]);
    paint(ctx, 15, -8 - flame, [
      flame ? '...#...' : '..#....',
      '..#f#..',
      '..#ff#.',
      '.#fff#.',
      '#fFFff#',
      '#fFyFf#',
      '#fFuyF#',
      '#fFuyF#',
      '.#FyF#.',
      '..###..'
    ]);
    paint(ctx, -2, -1, [
      '###########',
      '#ooooooooooo#',
      '#ooooohhhooooO#',
      '#oooohuuuhhooO#',
      '#ooohuwwuuuhOoOO#',
      '#ooohuwwuuuucOoO#',
      '#ooOhuuuuuuucOOO#',
      '#ooOhuuuuuuucOOO#',
      '#oooOhuuuuuuucOooO#',
      '#oooOhuuuuuuucOooO#',
      '#oooOhuuuuuucOooOO#',
      '#oooOOcuuuuucOOooO#',
      '#oooOOOccccccOOOoO#',
      '#OOOrR#######ROOOO#',
      '#w#w#w#.....#w#w#w#',
      '#####.......#####'
    ]);
    paint(ctx, -2, -3 + lift, [
      '##.........##',
      '##ooo.......ooo##',
      '#hooo.......oooO#',
      '#hoooo.........ooooO#',
      '#hooooO#.......#OoooOo#',
      '#ooOooO#.......#OooOoO#',
      '##O#oO#.........#Oo#O##',
      '.#####...........#####.'
    ]);
    paint(ctx, -2, -16 + lift, [
      '#######',
      '##hhhhhho##',
      '#hhwwhhooooo#',
      '#hhwhooooooooo#',
      '#hhooooooooooo#',
      '#hhooooooooooooO#',
      '#hoooooooooooooO#',
      '#hoooooooooooooO#',
      '#ooooooooooooooO#',
      '#ooooooooooooooO#',
      '#ooooooooooooooO#',
      '#ooooooooooooooooO#',
      '#ooooooooooooooooO#',
      '#OooooooooooooooOO#',
      '#OOooooooooooOOO#',
      '##OOoooooooOO##',
      '###OOOOOO###',
      '######'
    ]);
    window.dittoFace(ctx,-2,-8 + lift,mood);
  }

  function squirt(ctx, t, mood) {
    const lift = t < .42 ? -1 : 0;
    paint(ctx, 13, 1 + lift, [
      '######',
      '##baaaaB##',
      '#bbaBBaaaB#',
      '#baBDDBaaB#',
      '#aBDaaBaaB#',
      '#aaDaaBBB#',
      '##aBDDDD#',
      '#######'
    ]);
    paint(ctx, -1, -3, [
      '###########',
      '##vwuuuuuuwv##',
      '#vwuuuuuuuuuwv#',
      '#vwuccccccccccwv#',
      '#vwwCCCCCCCCCwwv#',
      '#vwuuuvvvvvvvuuuwv#',
      '#vwuvvuuuvuuuvvuwv#',
      '#vwucvuuuvuuuvcuwv#',
      '#vwcccvccvccvcccwv#',
      '#VwcccvccvccvcccwV#',
      '#VwcccvvvvvvvcccwV#',
      '#VwccvuuuuuvccwV#',
      '#vwcvuuuvuuuvcwv#',
      '#vwvuuuvcvuuuvwV#',
      '#VwuuuvcccvuuV#',
      '##VwccccccwV##',
      '##VwcccwV##',
      '#######'
    ]);
    for (const side of [-1,1]) {
      paint(ctx,-1 + side * 9, 7, [
        '####',
        '##baa#',
        '#bbaaaB#',
        '#baaaaB#',
        '#aaaaaB#',
        '#aBaBaB#',
        '#B#BB#B#',
        '##.##.##'
      ]);
    }
    paint(ctx, -1, -3 + lift, [
      '####..........####',
      '##bbaa#........#baaa##',
      '#bbaaaa#........#aaaaaB#',
      '#baaaaaa#........#aaaaaaB#',
      '#aaaaaaaB#........#BaaaaaaB#',
      '#aaaBaaaB#........#BaaaBaaB#',
      '#aB#BBB##..........##BBB#Ba#',
      '.######..............######.'
    ]);
    paint(ctx, -1, -16 + lift, [
      '#########',
      '##bbbbbbbaa##',
      '##bbwwbbaaaaaaB##',
      '#bbwwbbaaaaaaaaB#',
      '#bbwbbaaaaaaaaaaaB#',
      '#bbbaaaaaaaaaaaaBB#',
      '#bbaaaaaaaaaaaaaaaBB#',
      '#baaaaaaaaaaaaaaaaaB#',
      '#baaaaaaaaaaaaaaaaaB#',
      '#aaaaaaaaaaaaaaaaaaB#',
      '#aaaaaaaaaaaaaaaaaaB#',
      '#aaaaaaaaaaaaaaaaaBB#',
      '#BaaaaaaaaaaaaaaBB#',
      '#BBaaaaaaaaaaaBBBD#',
      '##BBaaaaaaaaBBB##',
      '##BBBBBBBBB##',
      '#########'
    ]);
    window.dittoFace(ctx,-1,-9 + lift,mood);
  }

  Object.assign(window.Forms ||= {}, {bulba, char, squirt});
})();
