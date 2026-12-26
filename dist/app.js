(() => {
'use strict';
const $=sel=>document.querySelector(sel);
const {actions,species,draw,paint,oval,talk}=Actors;
const {stamp,icon,rect,glint}=Pixels;
const {min,max,round,cos,sin,PI,abs,hypot}=Math;
const clamp=(n,lo,hi)=>max(lo,min(n,hi));
const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
const stage=$('#stage'), ctx=stage.getContext('2d'), arena=$('#arena');
const defaults={night:false,sound:true,effects:!reduced,items:true,size:100,speed:2};
const prefs={...defaults};
try{Object.assign(prefs,JSON.parse(localStorage.getItem('ditto-settings')))}catch{}
function save(){
  try{localStorage.setItem('ditto-settings',JSON.stringify(prefs))}catch{}
}
const forms=Object.keys(species);
const toys=[
  {key:'berry',x:.239,y:.38,forms:['jiggly','snorlax']},
  {key:'star',x:.766,y:.315,forms:['pikachu','eevee']},
  {key:'cap',x:.33,y:.63,forms:['bulba','char','gengar']},
  {key:'wing',x:.67,y:.585,forms:['squirt','umbreon']}
];
for(const toy of toys)Object.assign(toy,{n:0,inside:false,until:0});
const point={x:0,y:0,vx:0,vy:0,tx:0,ty:0};
let W,H,U,mobile,top,bottom,home,library=false,hasMoved=false,form='ditto',original='ditto';
let demo=false,mode='move',started=0,end=0,lastMotion=0,lastTap=null,spinDir=1,burstAt=0;
let dragging=false,press=null,hoverKey='',bounceAt=0,history=[],lastShake=0;
let stampTime=0,marked='',scrubbing=false,rate=1,phase=0,selection='move',prevForm='ditto';
let particles=[];
const contacts=new Map();
let gesture=null;
function resize(){
  if(library){paintLandscape($('#sky'),prefs.night);return}
  W=stage.width=arena.clientWidth;H=stage.height=arena.clientHeight;
  mobile=W<=760&&H>590;
  ctx.imageSmoothingEnabled=false;
  top=$('nav').getBoundingClientRect().bottom+4;
  bottom=$('.dock').getBoundingClientRect().top;
  home=round(top+(bottom-top)*.486);
  U=min(clamp(min(W/(mobile?134:258),(bottom-top)/104),1.55,6.5)*prefs.size/100,W/80,(bottom-top)/61);
  if(!hasMoved||demo)center();else target(point.tx,point.ty);
  $('#tip').style.top=round(home+U*19+10)+'px';
  paintLandscape($('#sky'),prefs.night);
}
function center(){
  Object.assign(point,{x:W/2,y:home,tx:W/2,ty:home,vx:0,vy:0});
}
function target(x,y){
  const pad=min(U*18,W*.18);
  point.tx=clamp(x,pad,W-pad);
  point.ty=clamp(y,(abs(x-W/2)<170||mobile?top:0)+U*13,bottom-U*16);
}
function label(el,txt,key){
  el.setAttribute('aria-label',txt);el.title=txt;
  if(key)icon(el.querySelector('i'),key);
}
function apply(){
  document.body.classList.toggle('night',prefs.night);
  label($('#night'),prefs.night?'切换到白天':'切换到夜晚',prefs.night?'sun':'moon');
  label($('#sound'),prefs.sound?'关闭音效':'开启音效',prefs.sound?'sound':'muted');
  feedback.mute(!prefs.sound);
  $('#effects').checked=prefs.effects;$('#items').checked=prefs.items;
  $('#speed').value=prefs.speed;$('#size').value=prefs.size;
  $('#scaleText').textContent=prefs.size+'%';
  $('#speedText').textContent=['很慢','舒缓','适中','灵敏','即刻'][prefs.speed];
  if(!prefs.effects)particles=[];
  if(!library)resize();
  else paintLandscape($('#sky'),prefs.night);
  save();
}
const dock=$('.dock'),grid=$('#actions'),atlas=$('#forms');
function makeTile(parent,key,text,callback){
  const button=document.createElement('button');
  button.className='tile';button.dataset.key=key;
  button.innerHTML='<canvas aria-hidden="true" width="60" height="48"></canvas><span></span>';
  button.lastChild.textContent=text;
  button.addEventListener('click',callback);
  parent.append(button);
  return button;
}
function tileArt(button,action,character,phase){
  const c=button.firstChild.getContext('2d');
  c.clearRect(0,0,60,48);c.imageSmoothingEnabled=false;c.save();c.translate(30,25);
  draw(c,character,action,phase,{thumb:true,still:button.parentElement===atlas});
  c.restore();
}
const poses={move:.15,tap:.49,copy:.26,bubble:.01,morph:.03,hold:.6,drag:.08,spin:.24,dizzy:.25,sleep:.16};
for(const [id,text,title] of actions){
  for(const parent of [dock,grid]){
    const el=makeTile(parent,id,text,()=>parent===dock?showcase(id):inspect(id));
    el.title=text+' · '+title;
    tileArt(el,id,'ditto',poses[id]);
    el.addEventListener('pointerenter',()=>hoverKey=id);
    el.addEventListener('pointerleave',()=>{hoverKey='';tileArt(el,id,'ditto',poses[id])});
  }
}
function addSpecies(key){
  const el=makeTile(atlas,key,species[key],()=>{
    prevForm=form;changeForm(key);inspect(selection==='morph'?'move':selection);
    feedback.play('morph');
  });
  tileArt(el,'move',key,.1);
}
forms.forEach(addSpecies);
function mark(parent,key){
  for(const btn of parent.children){
    const active=btn.dataset.key===key;
    btn.classList.toggle('active',active);
    btn.setAttribute('aria-pressed',String(active));
  }
}
function logo(){
  const logo=$('#brand');logo.width=45;logo.height=38;
  const c=logo.getContext('2d',{willReadFrequently:true});c.imageSmoothingEnabled=false;
  paint(c,'ditto',.18,'normal',21,20,1,1);
  stamp(c,'spark',39,6);
}
function spawn(x,y,count=7,pop=false){
  if(!prefs.effects)return;
  for(let i=0;i<count;i++){
    const a=PI*2*(i/count+Math.random()*.065),v=pop?4:1.2;
    particles.push({x,y,vx:v*cos(a),vy:v*sin(a)-.55,life:1,kind:i%4});
  }
  if(particles.length>90)particles.splice(0,particles.length-90);
}
function changeForm(key){
  if(key===form)return;
  prevForm=form;form=key;
  $('#live').textContent='当前形态，'+species[form];
  $('#restore').hidden=key===original;
  $('#restore span').textContent=species[key]+' · 变回原形';
  mark(atlas,key);
}
$('#restore').onclick=()=>{
  center();
  hasMoved=true;
  act('morph',durations.morph,true,original);
};
function randomForm(){
  const choices=forms.filter(x=>x!==form);
  return choices[Math.floor(Math.random()*choices.length)];
}
function act(id,ms,preview=false,key=null){
  const now=performance.now();
  mode=id;started=now;end=now+ms;demo=preview;lastMotion=now;
  if(id==='morph'){
    changeForm(key||randomForm());
    burstAt=now+ms*.46;
  }
  if(id==='tap'||id==='bubble'||id==='copy')spawn(point.x,point.y,8,true);
  if(id!=='move')feedback.play(id);
}
const durations={move:1650,tap:640,copy:1350,bubble:1500,morph:900,hold:1250,drag:1500,spin:860,dizzy:1600,sleep:2800};
function showcase(id){
  center();hasMoved=true;
  act(id,durations[id],true);
  $('#live').textContent=actions.find(a=>a[0]===id)[2]+(id==='morph'?' · '+species[form]:'');
}
function animatePoint(dt,now){
  const p=point;
  if(demo){
    const f=(now-started)/(end-started);
    if(mode==='move'){
      p.tx=W/2+min(165,W*.22)*sin(f*PI*2);
      p.ty=home-35*sin(f*PI*4);
    }else if(mode==='drag')p.ty=home-22*sin(f*PI);
  }
  // Analytic damped spring stays stable on high refresh screens and after a dropped frame.
  const freq=(dragging?33:[6,10,16,25,47][prefs.speed])*(reduced?2:1);
  const decay=Math.exp(-freq*dt);
  for(const key of ['x','y']){
    const d=p[key]-p['t'+key],v=p['v'+key],tmp=v+freq*d;
    p[key]=p['t'+key]+(d+tmp*dt)*decay;
    p['v'+key]=(v-tmp*freq*dt)*decay;
  }
}
function drawProps(now){
  for(let i=0;i<toys.length;i++){
    const toy=toys[i],s=max(1.6,min(3.5,Math.min(W/380,H/275)));
    const px=W*(mobile?[.16,.84,.21,.8][i]:toy.x);
    const py=top+(bottom-top)*((toy.y-.11)/.7)+sin(now/590+i*1.8)*(reduced?0:5);
    toy.px=px;toy.py=py;
    const dist=hypot(point.x-px,point.y-py);
    if(dist>U*13+11*s)toy.inside=false;
    if(!prefs.items)continue;
    if(!toy.inside&&!demo&&hasMoved&&!press&&mode==='move'&&dist<12*s+U*6&&now>toy.until){
      collect(toy,now);
    }
    const recover=clamp((now-toy.until)/300,0,1);
    if(recover<=0)continue;
    ctx.save();ctx.translate(round(px),round(py));ctx.scale(s*recover,s*recover);
    oval(ctx,0,14,8,1,'#75559b23');
    if(toy.key==='wing')ctx.scale(.86+.14*cos(now/180),1);
    stamp(ctx,toy.key,0,0);
    if(prefs.effects){
      glint(ctx,13,-8,(i+round(now/400))%2===1?2:1,'w');
      glint(ctx,-13,4,2,'w');
    }
    ctx.restore();
  }
}
function collect(toy,now){
  toy.inside=true;toy.until=now+2000;
  let next=toy.forms[toy.n++%toy.forms.length];
  if(next===form)next=toy.forms[toy.n++%toy.forms.length];
  act('morph',durations.morph,false,next);
}
function drawDust(now,dt){
  if(!prefs.effects)return;
  ctx.save();
  const n=mobile?10:22;
  for(let i=0;i<n;i++){
    const size=round(1.5+sin(now/640+i*9.3));
    ctx.save();
    ctx.translate(round(W*((i*19+5)%97)/97),round(top+(bottom-top)*((i*37+6)%89)/89+4*cos(i+now/760)));
    ctx.scale(2,2);glint(ctx,0,0,size,'#ffffffcf');ctx.restore();
  }
  const step=dt*60;
  particles=particles.filter(q=>{
    q.x+=q.vx*step;q.vy+=.018*step;q.y+=q.vy*step;
    q.life-=.029*step;
    if(q.life<0)return false;
    ctx.globalAlpha=min(1,q.life*2);
    ctx.save();ctx.translate(round(q.x),round(q.y));ctx.scale(2,2);
    glint(ctx,0,0,round(q.life*3),['#fff9a3','#fff','#be83ff','#ff9fb5'][q.kind]);ctx.restore();
    return true;
  });
  ctx.restore();
}
function renderStage(now,dt){
  if((mode!=='move'||demo)&&now>=end){
    if(demo)center();
    if(mode==='hold'||mode==='drag')bounceAt=now;
    mode='move';demo=false;lastMotion=now;
  }
  if(hasMoved&&!press&&mode==='move'&&!demo&&now-lastMotion>12500){
    mode='sleep';started=now;end=Infinity;
  }
  animatePoint(dt,now);
  ctx.clearRect(0,0,W,H);
  drawProps(now);
  if(mode==='morph'&&burstAt&&now>=burstAt){
    spawn(point.x,point.y,23,true);burstAt=0;
  }
  const p=point,vel=hypot(p.vx,p.vy),speed=clamp(vel/1100,0,1);
  if(mode==='move'&&speed>.36&&now-stampTime>62){spawn(p.x,p.y,2);stampTime=now}
  drawDust(now,dt);
  const idle=mode==='move'&&vel<12&&!demo;
  const elapsed=now-started;
  let f=mode==='move'||!Number.isFinite(end)?(elapsed/(idle||mode==='sleep'?2100:650))%1:clamp(elapsed/(end-started),0,1);
  if(reduced&&idle)f=0;
  const y=p.y+(idle&&!reduced?sin(now/500)*2:0);
  ctx.save();ctx.translate(round(p.x),round(y));ctx.scale(U,U);
  const bounce=now-bounceAt;
  const opts={dir:spinDir,speed,lean:clamp(p.vx/1400,-1,1),still:idle,blink:now%4170<120,
    bounce:bounceAt&&bounce<650?.33*sin(bounce/48)*Math.exp(-bounce/210):0};
  if(mode==='drag'&&press){
    const dx=p.x-press.x,dy=p.y-press.y;
    opts.length=clamp(hypot(dx,dy)/175,.3,1);
    opts.tilt=Math.atan2(dy,dx);
    const L=min(57,hypot(dx,dy)/U),a=opts.tilt;
    if(form==='ditto'){
      for(const layer of [1,0,-1]){
        for(let i=L;i>=1;i--){
          const r=round(2+10*(1-i/L)**2+3*(i/L)**5)+layer;
          const tx=round(-i*cos(a)),ty=round(-i*sin(a)+5*sin(i/L*PI));
          oval(ctx,tx,ty,r,r,layer===1?'k':layer===0?'#b776db':'#d39af2');
        }
      }
      for(const t of [.5,.8,1]){
        rect(ctx,-t*L*cos(a)-1,-t*L*sin(a)+5*sin(t*PI)-1,2,1,'#ffe4ff');
      }
    }
  }
  draw(ctx,mode==='morph'&&f<.46?prevForm:form,mode,f,opts);
  if(!hasMoved){
    const bob=round(sin(now/455));
    talk(ctx,24,-20+bob);
    if(prefs.effects){
      stamp(ctx,'spark',-24,-9-bob);
      glint(ctx,-29,1+bob,2,'w');glint(ctx,24,7-bob,3,'w');
    }
  }
  ctx.restore();
  if(mode==='morph'&&f>.44){
    ctx.fillStyle=prefs.night?'#fff7cf':'#533971';
    ctx.font='22px Fusion, sans-serif';ctx.textAlign='center';
    ctx.fillText(species[form]+'！',p.x,max(top+24,y-20*U));
  }
  if(marked!==mode){mark(dock,mode);marked=mode}
  $('#tip').classList.toggle('away',hasMoved);
}

function wake(x,y,interrupt=false){
  hasMoved=true;lastMotion=performance.now();
  if(demo||mode==='sleep'||interrupt){
    if(demo)history=[];
    mode='move';demo=false;end=0;
  }
  target(x,y);
}
function shake(x,y,now){
  const last=history.at(-1);
  if(last&&hypot(x-last.x,y-last.y)<20)return;
  history.push({x,y,now});
  history=history.filter(q=>now-q.now<690);
  let changes=0,dx=0,dy=0,dist=0;
  for(let i=1;i<history.length;i++){
    const vx=history[i].x-history[i-1].x,vy=history[i].y-history[i-1].y;
    if(dx*vx+dy*vy<-.65*hypot(dx,dy)*hypot(vx,vy))changes++;
    dx=vx;dy=vy;dist+=hypot(vx,vy);
  }
  if(changes>=3&&dist>260&&now-lastShake>1500){
    history=[];lastShake=now;act('dizzy',durations.dizzy);
  }
}
function endPress(){
  if(press)clearTimeout(press.timer);
  press=null;dragging=false;
}
function cancel(){
  endPress();contacts.clear();gesture=null;history=[];
  if(mode==='hold'||mode==='drag'){mode='move';bounceAt=performance.now()}
}
function roll(dir){
  spinDir=dir;
  if(mode!=='spin'||performance.now()-started>385)act('spin',durations.spin);
}
arena.addEventListener('pointerdown',e=>{
  e.preventDefault();
  arena.focus({preventScroll:true});
  const {clientX:x,clientY:y,button,pointerId:id}=e;
  arena.setPointerCapture(id);
  contacts.set(id,{x,y});
  if(contacts.size>1){
    endPress();lastTap=null;mode='move';
    gesture={scroll:false,max:contacts.size};
    return;
  }
  const now=performance.now();
  wake(x,y,true);
  if(button===2){lastTap=null;act('copy',durations.copy);return}
  if(button===1){lastTap=null;act('bubble',durations.bubble);return}
  if(button!==0)return;
  press={x,y,id,now,timer:setTimeout(()=>{
    if(!press||dragging)return;
    act('hold',Infinity);
  },435)};
});
arena.addEventListener('pointermove',e=>{
  const {clientX:x,clientY:y,pointerId:id}=e;
  if(!e.movementX&&!e.movementY&&e.pointerType==='mouse'&&!contacts.size&&(!hasMoved||x===point.tx&&y===point.ty))return;
  const previous=contacts.get(id);
  if(previous&&!gesture)contacts.set(id,{x,y});
  if(gesture){
    if(previous&&abs(y-previous.y)>14&&contacts.size>1){
      roll(Math.sign(y-previous.y));contacts.set(id,{x,y});gesture.scroll=true;
    }
    return;
  }
  if(e.pointerType==='touch'&&!contacts.has(id))return;
  wake(x,y);
  if(press&&id===press.id){
    if(!dragging&&hypot(x-press.x,y-press.y)>7){
      dragging=true;clearTimeout(press.timer);lastTap=null;
      act('drag',Infinity);
    }
  }else if(mode==='move')shake(x,y,lastMotion);
});
arena.addEventListener('pointerup',e=>{
  contacts.delete(e.pointerId);
  if(gesture){
    if(!contacts.size){
      if(!gesture.scroll){
        const id=gesture.max>2?'bubble':'copy';
        act(id,durations[id]);
      }
      gesture=null;
    }
    return;
  }
  if(press?.id!==e.pointerId)return;
  const now=performance.now(), {clientX:x,clientY:y}=e;
  const held=mode==='hold'||dragging;
  endPress();
  if(held){
    mode='move';bounceAt=now;lastMotion=now;lastTap=null;
    feedback.play('tap');spawn(point.x,point.y,8,true);
    return;
  }
  const hit=prefs.items&&toys.find(t=>now>t.until&&hypot(x-t.px,y-t.py)<max(34,U*10));
  if(hit){collect(hit,now);lastTap=null;return}
  if(lastTap&&now-lastTap.at<345&&hypot(x-lastTap.x,y-lastTap.y)<30){
    act('morph',durations.morph);lastTap=null;
  }else{
    act('tap',durations.tap);lastTap={x,y,at:now};
  }
});
arena.addEventListener('pointercancel',cancel);
arena.addEventListener('contextmenu',e=>e.preventDefault());
arena.addEventListener('auxclick',e=>e.preventDefault());
arena.addEventListener('wheel',e=>{
  if(e.ctrlKey||e.metaKey)return;
  e.preventDefault();
  feedback.unlock();
  if(press)return;
  wake(e.clientX,e.clientY);
  roll(Math.sign(e.deltaY||e.deltaX)||1);
},{passive:false});
window.addEventListener('blur',cancel);
window.addEventListener('resize',resize);
document.addEventListener('pointerdown',feedback.unlock,true);
document.addEventListener('keydown',e=>{
  feedback.unlock();
  if($('#preferences').open||e.ctrlKey||e.altKey||e.metaKey)return;
  if(e.key==='Escape'){
    cancel();
    if(library)show(false);
    else if(form!==original)act('morph',900,false,original);
    else {center();hasMoved=false;mode='move';demo=false}
    return;
  }
  if(library||e.target.closest('button,input'))return;
  const inc=e.shiftKey?90:30;
  const offsets={ArrowLeft:[-inc,0],ArrowRight:[inc,0],ArrowUp:[0,-inc],ArrowDown:[0,inc]};
  if(offsets[e.key]){
    e.preventDefault();const [x,y]=offsets[e.key];
    wake(point.tx+x,point.ty+y);
  }
  if(e.code==='Space'||e.code==='KeyT'){
    e.preventDefault();hasMoved=true;
    if(!e.repeat)act(e.code==='Space'?'tap':'morph',850);
  }
});
function show(open){
  cancel();library=open;demo=false;mode='move';
  hoverKey='';
  $('#playground').hidden=open;$('#library').hidden=!open;
  $('#book').setAttribute('aria-pressed',open);$('#play').setAttribute('aria-pressed',!open);
  if(open){inspect(selection);mark(atlas,form)}
  else {hasMoved=false;resize();center()}
}
function inspect(key){
  selection=key;phase=0;
  const [,name,verb,desc]=actions.find(a=>a[0]===key);
  $('#eventName').textContent=name+' · '+verb;
  $('#explain').textContent=desc;
  mark(grid,key);
  playFrames(true);
}
function playFrames(run){
  scrubbing=!run;
  label($('#pause'),run?'暂停':'播放',run?'pause':'play');
}
function renderSheet(dt){
  if(!scrubbing)phase=(phase+dt*rate/1.55)%1;
  const idx=Math.floor(phase*24);
  $('#scrub').value=idx;
  $('#frame').textContent=String(idx+1).padStart(2,'0')+' / 24';
  const s=selection==='morph'&&idx<11?(form==='ditto'?'pikachu':'ditto'):form;
  $('#sheetName').textContent=species[s];
  const c=$('#preview').getContext('2d');
  c.clearRect(0,0,420,300);
  c.save();c.imageSmoothingEnabled=false;c.translate(210,154);c.scale(5,5);
  if(selection==='move')c.translate(9*sin(phase*PI*2),0);
  draw(c,s,selection,idx/24,{speed:.45,lean:cos(phase*PI*2)});
  c.restore();
}
$('#pause').onclick=()=>playFrames(scrubbing);
$('#scrub').oninput=e=>{playFrames(false);phase=(Number(e.target.value)+.02)/24};
$('#rate').onclick=()=>{
  rate=rate===1?2:rate===2?.5:1;
  $('#rate').textContent=rate+'×';
};
$('#play').onclick=()=>show(false);
$('#book').onclick=()=>show(true);
$('#night').onclick=()=>{prefs.night=!prefs.night;apply()};
$('#sound').onclick=()=>{prefs.sound=!prefs.sound;apply();feedback.play('ui')};
const dialog=$('#preferences');
$('#settings').onclick=()=>{cancel();dialog.showModal()};
$('#close').onclick=()=>dialog.close();
dialog.addEventListener('click',e=>{
  const r=dialog.getBoundingClientRect();
  if(e.target===dialog&&(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom))dialog.close();
});
document.addEventListener('click',e=>{
  if(e.target.closest('button:not(.tile):not(#sound)'))feedback.play('ui');
},true);
for(const key of ['effects','items','size','speed']){
  $('#'+key).oninput=e=>{
    const input=e.target;
    prefs[key]=input.type==='range'?Number(input.value):input.checked;
    apply();
  };
}
function useImage(src){
  const pic=new Image();
  pic.onload=()=>{
    const f=Math.min(36/pic.width,32/pic.height);
    const w=round(f*pic.width),h=round(f*pic.height);
    window.Forms.custom=c=>c.drawImage(pic,-round(w/2),-round(h/2),w,h);
    original='custom';
    species.custom='自定义';
    if(!atlas.querySelector('[data-key="custom"]'))addSpecies('custom');
    tileArt(atlas.lastElementChild,'move','custom',0);
    changeForm('custom');$('#clear').hidden=false;
    try{
      localStorage.setItem('ditto-photo',src);
      $('#uploadTip').textContent='已替换。按 Esc 可回到自定义形态。';
    }catch{$('#uploadTip').textContent='仅本次使用，图片未保存。'}
  };
  pic.onerror=()=>$('#uploadTip').textContent='无法读取这张图片，请重试。';
  pic.src=src;
}
$('#import').onclick=()=>$('#upload').click();
$('#upload').onchange=e=>{
  const file=e.target.files[0];e.target.value='';
  if(!file)return;
  if(file.size>4*1024*1024){$('#uploadTip').textContent='请选择 4 MB 以内的图片。';return}
  if(!/^image\/(png|gif|webp|jpeg)$/.test(file.type)){$('#uploadTip').textContent='请选择 PNG、GIF、WebP 或 JPEG 图片。';return}
  const reader=new FileReader();
  reader.onload=()=>useImage(reader.result);
  reader.readAsDataURL(file);
};
function clearPhoto(){
  original='ditto';changeForm(original);
  delete window.Forms.custom;delete species.custom;
  atlas.querySelector('[data-key="custom"]')?.remove();
  try{localStorage.removeItem('ditto-photo')}catch{}
  $('#clear').hidden=true;$('#uploadTip').textContent='推荐透明背景的 PNG，仅保留在本机。';
}
$('#clear').onclick=clearPhoto;
$('#reset').onclick=()=>{
  Object.assign(prefs,defaults);
  clearPhoto();
  hasMoved=false;mode='move';demo=false;
  apply();dialog.close();
};
function repaint(){
  logo();
  document.querySelectorAll('[data-icon]').forEach(el=>icon(el,el.dataset.icon));
  for(const list of [dock,grid,atlas]){
    for(const tile of list.children){
      const key=tile.dataset.key;
      if(list===atlas)tileArt(tile,'move',key,.1);
      else tileArt(tile,key,'ditto',poses[key]);
    }
  }
  resize();
}
window.addEventListener('pageshow',repaint);
window.addEventListener('focus',repaint);
document.addEventListener('contextrestored',repaint,true);
label($('#settings'),'设置','gear');
apply();logo();mark(atlas,form);
try{const photo=localStorage.getItem('ditto-photo');if(photo)useImage(photo)}catch{}
let last=performance.now(),hoverTick=0;
function frame(now){
  const dt=min(.05,(now-last)/1000);last=now;
  if(!dialog.open){
    if(library)renderSheet(dt);else renderStage(now,dt);
    if(hoverKey&&!reduced&&now-hoverTick>60){
      const button=(library?grid:dock).querySelector('[data-key="'+hoverKey+'"]');
      if(button)tileArt(button,hoverKey,'ditto',now%1150/1150);
      hoverTick=now;
    }
  }
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);
})();
