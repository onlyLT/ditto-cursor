// Each row is one scanline. Parts move by whole pixels, independently of the face.
(() => {
  'use strict';
  function painter(palette) {
    const ink = { '#': '#38234e', ...palette };
    return rows => {
      const runs = [];
      rows.trim().split(/\s+/).forEach((row, y) => {
        for (let x = 0, end; x < row.length; x = end) {
          end = x + 1;
          while (row[end] === row[x]) ++end;
          if (row[x] !== '.') runs.push([x, y, end - x, ink[row[x]]]);
        }
      });
      return (ctx, x, y, flip = false) => {
        for (const [dx, dy, w, color] of runs) {
          ctx.fillStyle = color;
          ctx.fillRect(x + (flip ? 1 - dx - w : dx), y + dy, w, 1);
        }
      };
    };
  }

  const ghost = painter({
    s: '#51368b', v: '#7451ba', p: '#9471d8', a: '#b295ec', w: '#dac4ff', r: '#d18cc4'
  });
  const ghostHead = ghost(`
    ##......................##
    #a##..........#.......##v#
    #waa##....#..#a#....##ppv#
    #awaaa##.#a##ap#..##appvs#
    .#wapppa#apapppp##appppv#.
    .#aappppapppppppapppppvs#.
    .#apppppppppppppppppppvs#.
    ..#pppppppppppppppppppv#..
    ..#pppppppppppppppppppv#..
    ..#pppppppppppppppppppv#..
    .#appppppppppppppppppppv#.
    .#appppppppppppppppppppv#.
    .#appppppppppppppppppppvs#
    #aappppppppppppppppppppvs#
    #aprrrpppppppppppppprrrvs#
    #apppppppppppppppppppppvs#
    #pppppppppppppppppppppvvv#
    #pppppppppppppppppppppvvs#
    #ppppppppppppppppppppvvvs#
    .#pppppppppppppppppppvvv#.
    .#vpppppppppppppppppvvvs#.
    ..#vppppppppppppppvvvvs#..
    ..#vvpppppppppppvvvvvss#..
    ...#vvvpppppppvvvvvvss#...
    ....#vvvvvvvvvvvvvsss#....
    .....##ssvvvvvvssss##.....
    .......###ssssss###.......
    ..........######..........`);
  const ghostArm = ghost(`
    ....###
    ..##aap
    .#waapp
    .#apppp
    #appppp
    #pppppv
    #ppppv#
    #vvvsv#
    #s#s#s#
    .#.#.#.`);
  const ghostFoot = ghost(`
    ..#pppvvv#
    .#vpppvvv#
    .#ppppvvs#
    #ppppvvs#
    ##vpvvs#
    .##vs##
    ...##`);
  const ghostTail = ghost(`
    #v#
    #pv##
    #pppv####
    #vvvvvvs#
    #vvvvss#
    #ss##`);
  function gengar(ctx, t, mood) {
    const lift = Math.round(Math.sin(t * 2 * Math.PI));
    ghostTail(ctx, 10, 6 + lift);
    ghostFoot(ctx, -11, 8);
    ghostFoot(ctx, 10, 8, true);
    ghostHead(ctx, -13, -16);
    ghostArm(ctx, -17, -3 - lift);
    ghostArm(ctx, 16, -3 + lift, true);
    window.dittoFace(ctx, 0, -5, mood);
  }

  const bear = painter({
    s: '#245377', v: '#327792', b: '#4996a1', a: '#76c7c5', w: '#fffdf5', l: '#fff4c4',
    y: '#ffe2a9', c: '#eaa775', r: '#ffb391', p: '#bb735d', f: '#8d5251'
  });
  const bearBody = bear(`
    ..####....########....####..
    .#aaa#####aaaaaabb#####bbv#.
    .#aabaaaaabbbbbbbbbbbbbbbv#.
    .#abbbbabbbbbbbbbbbbbbbbvs#.
    .#abbb#y#bbbbbbbbbb#y#bbvs#.
    ..#bb#lly##bbbbbb##lly#bv#..
    ..#b#wlllyy##bb##llllyy#v#..
    ..#b#wlllllly##llllllly#v#..
    ..#b#wlllllllllllllllyy#v#..
    ..#b#wlllllllllllllllyy#v#..
    ..#b#ylllllllllllllllyy#v#..
    .#ab#yrrllllllllllllrry#vs#.
    .#abb#ylllllllllllllyy#bvs#.
    .#abb#ylllllllllllllyy#bvs#.
    .#ab#wlllllllllllllllyy#vs#.
    #abb#wlllllllllllllllyy#bvs#
    #ab#wlllllllllllllllllyy#vs#
    #ab#wlllllllllllllllllyy#vs#
    #ab#wlllllllllllllllllyy#vs#
    #ab#wlllllllllllllllllyy#vs#
    #ab#ylllllllllllllllllyc#vs#
    #abb#yllllllllllllllyyc#bvs#
    #bbb#yllllllllllllllyyc#bvs#
    .#bbb#yyyylllllllyyyc#bvvs#.
    .#bbbb##yyyyyyyyyycc##bvvs#.
    ..#vbbbb###cccccc###bbvvs#..
    ...#vbbbbbb######bbbvvvs#...
    ....##vvvvbbbbbbvvvvss##....
    ......###vvvvvvvvss###......
    .........##########.........`);
  const bearArm = bear(`
    ..##.##..
    .#ww#ww#.
    ##aaaaa##
    #waabbbbb
    #aabbbbbb
    #abbbbbbb
    .#bbbbbbb
    .#bbbbbbb
    ..#vbbbbb
    ...#vvbbb
    ....##vbb`);
  const bearFoot = bear(`
    ...##..##..
    ##.#w##ww#.
    #w##ww#ww#.
    .#wwllllly#
    .#ylllllly#
    ..#yllpppy#
    ..#ylppppf#
    ...#ypppff#
    ....#ycffy#
    .....#####.`);
  function snorlax(ctx, t, mood) {
    const wave = Math.round(Math.sin(t * Math.PI * 2));
    bearArm(ctx, -19, -7 - wave);
    bearArm(ctx, 18, -7 + wave, true);
    bearBody(ctx, -14, -16);
    bearFoot(ctx, -18, 5);
    bearFoot(ctx, 17, 5, true);
    window.dittoFace(ctx, 0, -7, mood);
  }

  const moon = painter({
    s: '#342e54', d: '#41416c', b: '#515780', a: '#676f96', h: '#929cc1',
    r: '#846283', o: '#d38137', y: '#ffce4f', l: '#fff796'
  });
  const moonHead = moon(`
    .....########.....
    ...##hhaaaaaa##...
    ..#haaayyyyaabb#..
    .#haaalbbbbyabbd#.
    .#aaaalaaaayabbd#.
    #haaaalaaaaybaabd#
    #aaaaayaaaaybaabd#
    #aaaaaybbbboaaabd#
    #aaaaaayyyyaaaabd#
    #aaaaaaaaaaaaaabd#
    #aaaaaaaaaaaaaabd#
    #aaaaaaaaaaaaabbd#
    .#aaaaaaaaaaaabd#.
    .#baaaaaaaaaabbd#.
    ..#baaaaaaaabbd#..
    ...##bbbbbbdd##...
    .....########.....`);
  const moonBody = moon(`
    ....#bbbbbbbb#....
    ...#baaaaaabbd#...
    ...#baaaaabbbd#...
    ..#bbaaaabbbbd#...
    ..#y#bbddbbbd#y#..
    ..#by#bddbbd#yb#..
    ..#by#yb#bby#yb#..
    ..#bo#yb#bby#od#..
    .#bbb#yb#bby#ddd#.
    #bbdd#bb#bbd#ddds#
    .####bdd#bddd####.
    .....#######......`);
  const moonEar = moon(`
    #........
    #h##.....
    #aab#....
    #aabb#...
    .#blyy#..
    .#lyyoo#.
    ..#oobd#.
    ..#aabbd#
    ...#abbd#
    ...#bbbd#
    ....#bbd#
    .....#dd#
    ......##.`);
  const moonTail = moon(`
    .............#
    ............#b#
    ..........##ab#
    ........##aabb#
    ......##lyaabd#
    .....#hablyyb#
    ....#haabbbyy#
    ...#aabbbbdo#
    .##abbbbddd#
    #bbbbbbdd##
    #bbbbb###
    ######`);
  function umbreon(ctx, t, mood) {
    const wave = Math.round(Math.sin(t * Math.PI * 2));
    moonTail(ctx, 3, -2 + wave);
    moonBody(ctx, -11, 3);
    moonEar(ctx, -15, -17 + Math.max(0, wave));
    moonEar(ctx, 10, -17 + Math.max(0, -wave), true);
    moonHead(ctx, -11, -10);
    window.dittoFace(ctx, -2, -1, mood);
  }

  Object.assign(window.Forms ||= {}, { gengar, snorlax, umbreon });
})();
