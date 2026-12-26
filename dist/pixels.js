// All pixel art is drawn on integer grids, then scaled without smoothing.
window.Pixels = (() => {
  const palette = {k:'#37264e',K:'#544071',w:'#fffdfb',i:'#d7c5f6',a:'#ae87e9',v:'#865ab6',
    p:'#ff9abc',r:'#fa5775',R:'#bc3e61',b:'#59cbe9',B:'#508ad1',u:'#a1f4ff',y:'#ffde50',
    Y:'#eb8b38',l:'#ffffa5',g:'#92df72',G:'#3ca579',t:'#38bba8',c:'#ffcb83',h:'#ffefe1'};
  const maps={
    pad:[
      '..kkkk....kkkk..','.kwwwwkkkkwwwwk.','kwwwwwwwwwwwwwwk','kwwkwwwwwwwwkwwk',
      'kwkkkwwwwwkrkwwk','kwwkwwwwwkwkwwwk','kwwwwwwwwwkwwwik','kwiikkkkkkkiiwik',
      'kiik........kiik','.kk..........kk.'],
    book:[
      '..kkkk...kkkk..','.kwwwwk.kwwwwk.','kkwwwwwkwwwwwkk','kkiiiiikwiiiikk','kawwwwwkwwwwwak',
      'kawiiii kiiiiwak'.replace(' ',''),'kawwwwwkwwwwwak','kakkkkkkkkkkkak','kaaaaakikaaaaak','kkkkkkkikkkkkkk','......kkk......'],
    sound:[
      '......kk.......','.....kwk...k...','....kwwk....k..','.kkkwwwk..k..k.','kwwwwwwk...k.k.',
      'kwwwwwwk...k.k.','kwwwwwwk...k.k.','kiiikwwk..k..k.','.kkkkiik....k..','.....kik...k...','......kk.......'],
    muted:[
      '......kk.......','.....kwk.......','....kwwk.......','.kkkwwwk..k...k','kwwwwwwk...k.k.',
      'kwwwwwwk....k..','kwwwwwwk...k.k.','kiiikwwk..k...k','.kkkkiik.......','.....kik.......','......kk.......'],
    moon:[
      '.....kkkk....','...kklyyk....','..klllyk...Y.','.klllyk...YlY','.kllyyk....Y.',
      'klyyyyk......','klyyyyk......','klyyyyyk....k','kyyyyyyykkkkk','.kyyyyyyyyyk.',
      '.kYyyyyyyyyk.','..kYYyyyyYk..','...kkYYYkk...','.....kkk.....'],
    sun:[
      '......k......','..k...k...k..','...k.....k...','.....kkk.....','....klllk....','...klyyyyk...',
      'kk.klyyyyK.kk','...kyyyyYk...','....kYYYk....','.....kkk.....','...k.....k...','..k...k...k..','......k......'],
    gear:[
      '.....kkkk.....','.....kwwk.....','..kkkkiikkkk..','.kwwiwwwwiwwk.','.kiwwwwwwwwik.',
      '..kwwkkkkwwk..','kkwwk....kwwkk','kw iwk....kw iwk'.replaceAll(' ',''),'kiiwk....kwiik',
      'kkwwk....kwwkk','..kwwkkkkwwk..','.kiwwwwwwwwik.','.kwwiwwwwiwwk.','..kkkkiikkkk..','.....kwwk.....','.....kkkk.....'],
    pointer:['kk..........','kwk.........','kwwk........','kwwwk.......','kwwwwk......','kwwwwwk.....','kwwwwwwk....','kwwwwwwwk...','kwwwwwwwwk..','kwwwwkkkkkk.','kwwkwwk.....','kwk.kwwk....','kk..kwwk....','.....kk.....'],
    heart:['.kkk..kkk.','kpppkkpppk','kpwprrpppk','krrrrrrrrk','krrrrrrrrk','.krrrrrrk.','..krrrrk..','...kRRk...','....kk....'],
    spark:['....k....','...klk...','...kyk...','..klyk...','.klyyykk.','klyyyyyyk','.kkyyykk.','...kyk...','...kyk...','...kYk...','....k....'],
    pause:['kkk..kkk','kkk..kkk','kkk..kkk','kkk..kkk','kkk..kkk','kkk..kkk','kkk..kkk','kkk..kkk','kkk..kkk'],
    play:['kk......','kkkk....','kkkkkk..','kkkkkkk.','kkkkkkkk','kkkkkkk.','kkkkkk..','kkkk....','kk......'],
    close:['kk.....kk','kkk...kkk','.kkk.kkk.','..kkkkk..','...kkk...','..kkkkk..','.kkk.kkk.','kkk...kkk','kk.....kk'],
    berry:[
      '.........kkk........','....kkk.klgk..kkk...','...kglgkkggkkkggk...','...kgggggggGggGk....',
      '....kkGgggGggGGkk...','..kkrrkkggGkkrrrkk..','.kprrkggkkGgGkppprk.','kprrkkkkrrkkkrrpprrk',
      'kpwprrrrrrrrrrrrrrrk','kpprryrrryrrrryrrrRk','kprrrrrrrrrrrrrrrrRk','krryrrryrrrryrrryRRk',
      '.krrrrrrrrrrrrrrRRk.','.krrryrrryrrrryrRRk.','..krrrrrrrrrrrrRRk..','..krrryrrrrryrRRRk..',
      '...krrrrrrrrrRRRk...','....krrrryrrRRRk....','.....kkrrrRRRkk.....','.......kkkkkk.......'],
    star:[
      '.........kk.........','........kllk........','........klyk........','.......kllyyk.......','.......klyyyk.......',
      '......klyyyyyk......','.kkkkklllyyyyYkkkkk.','kllllllyyyyyyyyyyyy k'.replace(' ',''),'klyyyyyyyyyyyyyyyyYk',
      '.klyyyyyyyyyyyyyyYk.','..kyyyyyyyyyyyyyYk..','...kYyyyyyyyyyyYk...','....kyyyyyyyyyyk....',
      '....klyyyyyyyyYk....','...klyyyyyyyyyYYk...','...klyyyyYYyyyyYk...','...klyyYkkkkYyyYk...',
      '..klyYkk....kkYYYk..','..kYkk........kkYk..','..kk............kk..'],
    cap:[
      '......kkkkkkkk......','....kkwrrrppwwkk....','...kwwwwrrpwwwwrk...','..krrwwrrrppwwrrrk..',
      '.krprrrrrrrrrrrrrRk.','.kpprrrrwwwwrrrrrRk.','kwwwrrrwwwwwwrrrwwwk','kwwwrrrwwwwwwrrrwwik',
      'kwwirrrrwwwwrrrrrii k'.replace(' ',''),'krrrrrrrrrrrrrrrrRRk','kRRRRRRRRRRRRRRRRRRk','.kkkkkkkkkkkkkkkkkk.',
      '.....kchhhhhhck.....','.....khhhwwhhck.....','....khhhwwwhhcck....','....khhhhhhhhcck....',
      '....kchhhhhhccck....','.....kcccccccck.....','......kkkkkkkk......'],
    wing:[
      '......k......k......','.kk....k....k....kk.','kwwkk...k..k...kkwwk','kwuuukk..kk..kkuuuwk',
      'kuwuuuuk.kk.kuuuuwuk','kuuuubbbkkkkbbbuuuuk','kbuubbbbkppkbbbb uubk'.replace(' ',''),'.kbbbbBBkrrkBBbbbbk.',
      '..kkBBBAkrrkABBBkk..','....kkkkkrrkkkkk....','...kuubBkrrkBbbu k...'.replace(' ',''),'..kuubbBkkkkBbbuuk..',
      '..kubbBik..kiBbbuk..','..kbbBik....kiBbbk..','...kkik......kikk...','.....k........k.....'],
    z:['kkkkk','...kk','..kk.','.kk..','kkkkk'],
  };
  function rect(c,x,y,w,h,color){
    c.fillStyle=palette[color]||color;c.fillRect(Math.round(x),Math.round(y),w,h);
  }
  function stamp(c,pattern,x,y,s=1,colors=palette){
    const rows=typeof pattern==='string'?maps[pattern]:pattern;
    y=Math.round(y-rows.length*s/2);
    const left=Math.round(x-rows[0].length*s/2);
    rows.forEach((row,j)=>{
      for(let i=0;i<row.length;i++){
        if(row[i]==='.') continue;
        c.fillStyle=colors[row[i]]||'#8866dd';
        c.fillRect(left+i*s,y+j*s,s,s);
      }
    });
  }
  function icon(el,key){
    el.dataset.icon=key;
    const art=document.createElement('canvas');
    art.width=art.height=16;
    stamp(art.getContext('2d'),key,8,8);
    el.replaceChildren(art);
  }
  function glint(c,x,y,size,color='w'){
    rect(c,x,y-size,1,size*2+1,color);
    rect(c,x-size+1,y,size*2-1,1,color);
  }
  document.querySelectorAll('[data-icon]').forEach(el=>icon(el,el.dataset.icon));
  const cursor=document.createElement('canvas');
  cursor.width=cursor.height=28;
  stamp(cursor.getContext('2d'),'pointer',12,14,2);
  document.querySelector('#arena').style.cursor='url('+cursor.toDataURL()+') 1 1,auto';
  return {palette,rect,stamp,icon,glint};
})();
