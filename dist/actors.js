// The face stays put while the rest of the sprite changes species.
window.Actors = (() => {
  const {rect,stamp,glint}=Pixels;
  const {sin,cos,PI,round,abs,max,min}=Math, tau=PI*2;
  const ink='#38234e';
  const actions=[
    ['move','移动','跟随','移动鼠标或手指，百变怪会追上来。移动得越快，身体拉得越长。'],
    ['tap','左键','弹跳','单击或轻触，让百变怪高兴地跳起来。'],
    ['copy','右键','分身','点右键或用双指轻触，分裂成两只小小的百变怪，再合成一只。'],
    ['bubble','中键','泡泡','按下滚轮，百变怪会吹出一颗泡泡，把自己包起来。'],
    ['morph','双击','变身','双击随机变身，碰到道具也能变身。按 Esc 恢复原形。'],
    ['hold','长按','压扁','按住半秒，它会摊成软乎乎的一滩。松开就弹起来。'],
    ['drag','拖拽','拉伸','按下并拖动，像拉橡皮糖一样拉长它。松开试试看！'],
    ['spin','滚轮','翻滚','滚动滚轮或双指滑动，让它顺着滚动方向翻跟头。'],
    ['dizzy','摇晃','晕乎乎','快速左右晃动几次，百变怪就会眼冒金星。'],
    ['sleep','休息','打瞌睡','静置一会儿，它就会慢慢睡着。轻轻移动就能叫醒它。']
  ];
  const species={ditto:'百变怪',pikachu:'皮卡丘',bulba:'妙蛙种子',char:'小火龙',squirt:'杰尼龟',
    eevee:'伊布',jiggly:'胖丁',gengar:'耿鬼',snorlax:'卡比兽',umbreon:'月亮伊布'};
  const draws=window.Forms ||= {};
  const art=document.createElement('canvas');
  art.width=art.height=48;
  const a=art.getContext('2d');
  a.imageSmoothingEnabled=false;

  window.dittoFace=(c,cx,cy,mood)=>{
    c.save();c.translate(round(cx),round(cy));
    for(const side of [-1,1]){
      const x=side*5;
      if(mood==='sleep'||mood==='blink'){
        rect(c,x-2,1,4,1,ink);
        if(mood==='sleep')rect(c,x-2*side-(side===-1?1:0),0,1,1,ink);
      }else if(mood==='dizzy'){
        stamp(c,['k..k','.kk.','.kk.','k..k'],x,1);
      }else if(mood==='happy'){
        stamp(c,['.kk.','k..k'],x,1);
      }else rect(c,x-1,0,2,2,'#291b3d');
    }
    if(mood==='happy'){
      stamp(c,['kk......kk','kkkkkkkkkk','.krrrrrrk.','..kppppk..','...kkkk...'],0,5);
    }else if(mood==='dizzy'){
      stamp(c,['..kkkkkk..','kk......kk'],0,5);
    }else if(mood==='bubble'){
      stamp(c,['.kk.','kppk','.kk.'],0,4);
    }else{
      rect(c,-6,3,2,1,ink);rect(c,4,3,2,1,ink);rect(c,-4,4,8,1,ink);
    }
    c.restore();
  };

  // End points of horizontal runs. The rolling outline moves independently of the face.
  const outline=[
    [[-4,-1]], [[-6,1],[6,9]], [[-7,11]], [[-8,12]],
    [[-13,12]], [[-15,13]], [[-16,13]], [[-16,14]], [[-16,16]], [[-16,17]],
    [[-16,18]], [[-15,18]], [[-15,18]], [[-14,17]], [[-14,16]], [[-14,15]],
    [[-14,14]], [[-14,14]], [[-15,15]], [[-16,16]], [[-17,17]], [[-18,17]],
    [[-18,18]], [[-18,18]], [[-18,18]], [[-17,18]], [[-16,17]],
    [[-14,-10],[-7,6],[10,16]], [[-5,4]]
  ];
  draws.ditto=(c,t,mood)=>{
    const mask=new Uint8Array(48*40);
    for(let j=0;j<outline.length;j++){
      for(const [l,r] of outline[j]){
        const offset=round(sin(t*tau)*min(1,max(0,(18-j)/10)));
        const flow=j>=21?round(sin(t*tau)*.74):0;
        mask.fill(1,(j+2)*48+24+l+offset-flow,(j+2)*48+25+r+offset+flow);
      }
    }
    if(mood==='happy'){
      for(let j=0;j<13;j++){
        const w=[1,3,4,4,4,4,4,4,4,4,4,3,2][j];
        for(let side of [-1,1]){
          const idx=(j+3)*48+24+side*(16-round(j/6));
          mask.fill(1,idx-w,idx+w+1);
        }
      }
    }
    for(let y=0,j=2*48;y<29;y++,j+=48){
      for(let x=-22;x<=22;x++){
        const idx=j+x+24;
        if(!mask[idx])continue;
        let color='#d39af2';
        if(!mask[idx+1]||!mask[idx-1]||!mask[idx+48]||!mask[idx-48])color=ink;
        else if(!mask[idx+96]||!mask[idx+2])color='#9656be';
        else if(y>22+round(1.7*cos(x*.42))||!mask[idx+144]||!mask[idx+3])color='#b776db';
        else if(!mask[idx-96]||!mask[idx-2]||(!mask[idx-144]&&x<3))color='#f7cdff';
        else if(y<5||(!mask[idx-192]&&y<14))color='#e3affb';
        rect(c,x,y-14,1,1,color);
      }
    }
    const sway=round(sin(t*tau));
    rect(c,-5+sway,-11,4,1,'#fff3ff');rect(c,-6+sway,-10,2,1,'#fff3ff');
    rect(c,-13+sway,-8,3,1,'#fff3ff');rect(c,-14+sway,-7,2,2,'#fff3ff');
    rect(c,6+sway,-11,3,1,'#fce5ff');
    rect(c,-10,-2,3,1,'#fd94c9');rect(c,7,-2,3,1,'#fd94c9');
    window.dittoFace(c,0,-6,mood);
  };

  function oval(c,x,y,rx,ry,color){
    for(let k=-ry;k<=ry;k++){
      const d=round(rx*Math.sqrt(1-k*k/(ry+.4)**2));
      rect(c,x-d,y+k,1+2*d,1,color);
    }
  }
  function paint(c,key,t,mood,x,y,sx,sy,angle=0){
    a.clearRect(0,0,48,48);
    a.save();a.translate(24,24);
    (draws[key]||draws.ditto)(a,t,mood);
    a.restore();
    c.save();
    c.translate(round(x),round(y));
    if(angle)c.rotate(angle);
    const w=round(24*sx),h=round(24*sy);
    c.drawImage(art,-w,-h,2*w,2*h);
    c.restore();
  }
  function talk(c,x,y){
    c.save();c.translate(round(x),round(y));
    for(let j=0;j<2;j++){
      const col=j?'w':ink;
      rect(c,-9+j,-4,19-j*2,9,col);rect(c,-7,-6+j,15,13-2*j,col);
      rect(c,-8+j,-5+j,17-2*j,11-2*j,col);
    }
    stamp(c,['kwwwwk','kwwwk.','kwwk..','kwk...','kk....'],-4,8);
    stamp(c,'heart',0,0,1,{...Pixels.palette,k:'#953554'});
    c.restore();
  }

  // Positions are in sprite pixels. Preview thumbnails, the stage and the frame viewer share this rig.
  function draw(c,key,id,t,opts={}){
    const {thumb=false,still=false,speed=0,lean=0,dir=1,blink=false}=opts;
    const st=sin(t*tau), ct=cos(t*tau);
    let sx=1,sy=1,x=0,y=0,angle=0,mood=blink?'blink':'normal',shadow=14;
    let aux=false;
    if(id==='move'){
      if(still){ sy=1+.035*st;sx=1-.025*st;y=-.8*st; }
      else {
        const stretch=thumb?.66:speed;
        x=thumb?4:0;y=-abs(st)*2;
        sx=1+.25*stretch;sy=1-.2*stretch;angle=thumb?.12:lean*.21;
        if(thumb||stretch>.52){
          for(let i=0;i<3;i++)rect(c,lean<0?20:-25-i%2*3,-4+i*5,5+i%2*3,1,'K');
        }
      }
    }
    if(id==='tap'){
      const jump=sin(PI*t);
      sy=.7+.38*jump;sx=1.19-.28*jump;
      y=14*(1-sy)-(thumb?5:10)*jump;shadow=round(14-5*jump);
      mood='happy';
    }
    if(id==='copy'){
      const f=thumb?1:min(1,sin(PI*t)*1.7);
      sx=sy=1-.37*f; x=13*f; y=(1-sy)*10-st*2; aux=true; shadow=10;
    }
    if(id==='bubble'){sx=sy=.76;y=-2+st*2;mood='bubble';shadow=11}
    if(id==='hold'){sx=1.22+.06*st;sy=.45-.04*st;y=14*(1-sy);mood='blink';shadow=19}
    if(id==='drag'){
      if(thumb||opts.length===undefined){
        angle=.58;sx=.67;sy=1.27+.09*st;y=-1;
      }else {
        const across=abs(cos(opts.tilt)), down=abs(sin(opts.tilt));
        sx=1+opts.length*(.45*across-.27*down);
        sy=1+opts.length*(.45*down-.27*across);
        angle=.32*sin(opts.tilt*2);
      }
    }
    if(id==='spin'){angle=dir*tau*(1-(1-t)**2);sx=.85;sy=.89;y=-2;shadow=11}
    if(id==='dizzy'){angle=.18*sin(t*tau*2);x=2*st;y=3;sy=.8;mood='dizzy'}
    if(id==='sleep'){sx=1.06;sy=.65+.045*st;y=14*(1-sy);mood='sleep';shadow=16}
    if(id==='morph'){
      const flash=sin(PI*t)**6;
      sy=1-.5*flash;sx=1+.32*flash;y=12*(1-sy);
      if(thumb)key='pikachu';
    }
    if(opts.bounce){sy*=1+opts.bounce;sx*=1-opts.bounce*.65}
    if(!thumb||id!=='copy')oval(c,0,16,shadow,1,'#5e368638');
    if(aux){
      oval(c,-x,16,10,1,'#5e368630');
      paint(c,key,t,'normal',-x,(1-sy)*10+st*2,sx,sy,-.1);
    }
    if(id==='bubble'){
      oval(c,0,y,18,18,'#78a6dc');oval(c,0,y,17,17,'#fff');oval(c,0,y,16,16,'#b8efff');
      oval(c,1,y+1,14,14,'#d9effe');
    }
    paint(c,key,t,mood,x,y,sx,sy,angle);
    if(id==='tap'){
      stamp(c,'heart',14,thumb?-12:-18+st);
      glint(c,-17,-12+st,2,'Y');
    }
    if(id==='spin'){
      for(const s of [-1,1]){
        rect(c,s*19,-5*s,1,7,'v');rect(c,s*18,-9*s,1,4,'v');
        rect(c,s*16,-10*s,2,1,'v');rect(c,s*15,-11*s,3,1,'v');
      }
    }
    if(id==='bubble'){
      stamp(c,['..www','.ww..','ww...','w....'],-10,y-10);
      rect(c,12,y+9,2,2,'w');
    }
    if(id==='sleep'){
      stamp(c,'z',12,-8-st);stamp(c,'z',19,-15+st);
    }
    if(id==='hold'){
      stamp(c,['..kkk..','..kkk..','..kkk..','..kkk..','..kkk..','kkkkkkk','.kkkkk.','..kkk..','...k...'],0,-10+st*2,1,{k:'#9573c3'});
      rect(c,-19,1,2,3,'v');rect(c,18,0,2,3,'v');
    }
    if(id==='drag'&&opts.length===undefined){
      stamp(c,'pointer',12,-12);
      rect(c,-18,14,3,1,'v');
    }
    if(id==='dizzy'){
      for(let i=0;i<3;i++){
        const beta=(t+i/3)*tau;
        const p=round(16*cos(beta)),q=-12+round(5*sin(beta));
        stamp(c,['..K..','.KyK.','KylyK','.KyK.','..K..'],p,q);
      }
    }
    if(id==='morph'){
      for(let i=0;i<5;i++){
        const beta=(i/5+.16*t)*tau;
        glint(c,21*cos(beta),17*sin(beta),i%2+2,i%2?'Y':'y');
      }
    }
  }
  return {actions,species,draw,oval,talk,paint};
})();
