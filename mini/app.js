(function(){
'use strict';
// GitHub Pages has no floating mini-tool close/share controls.
if (location.hostname.endsWith('.github.io')) document.documentElement.classList.add('web');
var byId=function(id){return document.getElementById(id);};
var field=byId('field'), stage=byId('stage'), c=stage.getContext('2d');
var names=['百变怪','皮卡丘','妙蛙种子','小火龙','杰尼龟','伊布','胖丁','耿鬼','卡比兽','月亮伊布'];
var buttons=[], actions=Array.prototype.slice.call(document.querySelectorAll('[data-action]'));
var species=0, sheet=null, prior=null, request=0, sound=false;
var effects={tap:620,copy:1320,bubble:1520,spin:810,dizzy:1480,morph:720};
var captions={tap:'戳一下，跳一下！',copy:'哪一只是本体？',bubble:'躲进泡泡里',spin:'翻个跟头',dizzy:'晕乎乎的…',hold:'松手让我弹起来',drag:'再拉长一点点…',sleep:'睡着啦，轻轻点一下叫醒它'};
var active='idle', start=0, last=performance.now(), lastMove=last, tick=0, special=0;
var w=0,h=0,side=0,x=0,y=0,x1=0,y1=0,vx=0,vy=0,ang=0;
var held=null, tap=null, reverse=false, frame=0, currentHint='';
var clamp=function(v,l,u){return Math.max(l,Math.min(u,v));};
var rest='轻点弹跳 · 按住拖一拖 · 双击变身';
function hint(msg){if(currentHint!==msg){currentHint=msg;byId('hint').textContent=msg;}}
function note(name){if(sound&&window.feedback){feedback.unlock();feedback.play(name);}}
function act(name,now){
    active=name;start=lastMove=now;tick=0;
    if(name!=='idle' && name!=='move' && name!=='sleep')note(name);
    hint(captions[name]||(name==='morph'?'变身成功 · '+names[species]:rest));
    actions.forEach(function(b){b.setAttribute('aria-pressed',String(b.dataset.action===name));});
}
function resize(){
    w=field.clientWidth;h=field.clientHeight;
    if(!w||!h)return;
    var d=Math.min(window.devicePixelRatio||1,2);
    stage.width=Math.round(w*d);stage.height=Math.round(h*d);c.setTransform(d,0,0,d,0,0);
    side=Math.min(w*.60,h*.91,248);
    x=x1=w/2;y=y1=h*.52;vx=vy=0;
}
function target(px,py){
    var r=side*.34;
    x1=clamp(px,r,w-r);y1=clamp(py,r,h-r);
}
function home(){target(w/2,h*.52);x=x1;y=y1;vx=vy=ang=0;}
function change(n,first){
    var id=++request;
    if(sheet&&species===n){
        act('tap',performance.now());home();return;
    }
    var next=new Image();
    next.onload=function(){
        if(id!==request)return;
        prior=sheet;sheet=next;species=n;
        byId('placeholder').style.display='none';
        byId('current').textContent=names[n];
        buttons.forEach(function(b,i){b.setAttribute('aria-pressed',String(i===n));});
        home();
        act(first?'idle':'morph',performance.now());
        if(!frame)frame=requestAnimationFrame(update);
    };
    next.onerror=function(){if(id===request)hint('这只走丢了，点一下头像重试');};
    next.src='./assets/s'+n+'.png';
}
function random(){var k=Math.floor(Math.random()*(names.length-1));change(k>=species?k+1:k);}
names.forEach(function(name,i){
    var b=document.createElement('button'), icon=document.createElement('i'), label=document.createElement('span');
    b.type='button';icon.className='thumb';icon.style.backgroundPosition=(i/9*100)+'% 50%';
    label.textContent=name;
    b.appendChild(icon);b.appendChild(label);byId('forms').appendChild(b);
    b.addEventListener('click',function(){tap=null;change(i);});
    buttons.push(b);
});
actions.forEach(function(b){
    b.addEventListener('click',function(){
        if(!sheet)return;
        home();tap=null;reverse=false;act(b.dataset.action,performance.now());
    });
});
byId('reset').addEventListener('click',function(){tap=null;change(0);});
byId('random').addEventListener('click',function(){tap=null;random();});
byId('sound').addEventListener('click',function(){
    sound=!sound;
    this.setAttribute('aria-label',sound?'关闭音效':'开启音效');
    this.setAttribute('aria-pressed',String(sound));
    if(window.feedback){feedback.mute(!sound);note('ui');}
});
function position(e){var box=field.getBoundingClientRect();return {x:e.clientX-box.left,y:e.clientY-box.top};}
function down(e){
    if(!sheet||held)return;
    var a=position(e),now=performance.now();
    if(e.button===2||e.button===1){act(e.button===2?'copy':'bubble',now);return;}
    held={x:a.x,y:a.y,t:now,id:e.pointerId,dir:0,swings:0,sx:a.x};
    if(field.setPointerCapture)try{field.setPointerCapture(e.pointerId);}catch(ignore){}
    act('idle',now);
}
function move(e){
    if(!sheet)return;
    var a=position(e),now=performance.now();
    if(!held){
        if(e.pointerType==='mouse'&&(active==='idle'||active==='move'||active==='sleep')){
            target(a.x,a.y);
            if(active!=='move')act('move',now);lastMove=now;
        }
        return;
    }
    if(e.pointerId!==held.id)return;
    if(Math.hypot(a.x-held.x,a.y-held.y)>7){
        if(active!=='drag'){act('drag',now);tap=null;}
        target(a.x,a.y-(e.pointerType==='touch'?side*.27:0));
        var dx=a.x-held.sx;
        if(Math.abs(dx)>28){
            if(held.dir&&held.dir*dx<0)held.swings++;
            held.dir=Math.sign(dx);held.sx=a.x;
        }
    }
}
function up(e){
    if(!held||e.pointerId!==held.id)return;
    var a=position(e),now=performance.now(),p=held;held=null;
    if(active==='drag'||active==='hold'||now-p.t>415){
        tap=null;
        if(p.swings>=3&&now-p.t<1300)act('dizzy',now);
        else if(Math.abs(a.y-p.y)>80&&now-p.t<380){reverse=a.y<p.y;act('spin',now);}
        else act('tap',now);
        return;
    }
    if(tap&&now-tap.t<350&&Math.hypot(tap.x-a.x,tap.y-a.y)<36){tap=null;random();}
    else {tap={x:a.x,y:a.y,t:now};target(a.x,a.y);act('tap',now);}
}
function cancel(){held=null;tap=null;act('idle',performance.now());}
field.addEventListener('pointerdown',down);
field.addEventListener('pointermove',move);
field.addEventListener('pointerup',up);
field.addEventListener('pointercancel',cancel);
field.addEventListener('contextmenu',function(e){e.preventDefault();});
field.addEventListener('wheel',function(e){
    e.preventDefault();
    if(!held && (active!=='spin'||performance.now()-start>390)){
        reverse=e.deltaY<0;act('spin',performance.now());
    }
},{passive:false});
field.addEventListener('keydown',function(e){
    if(e.key==='Enter'||e.key===' '){e.preventDefault();act('tap',performance.now());}
    if(e.key==='t')random();
});
function spark(cx,cy,r,fill){
    c.beginPath();
    for(var j=0;j<8;j++){
        var t=j*Math.PI/4,rad=j%2===0?r:r*.34;
        c.lineTo(cx+Math.cos(t)*rad*.8,cy+Math.sin(t)*rad);
    }
    c.closePath();c.fillStyle=fill;c.fill();
}
function update(now){
    frame=requestAnimationFrame(update);
    if(!sheet||!w||!h||now-tick<(active==='idle'||active==='sleep'?42:15))return;
    var dt=clamp((now-last)/1000,.001,.055);last=now;tick=now;
    if(held&&active==='idle'&&now-held.t>=415)act('hold',now);
    if(effects[active]&&now-start>effects[active]){prior=null;act('idle',now);}
    if(active==='move'&&now-lastMove>240)act('idle',now);
    if(!held&&active==='idle'&&now-lastMove>12500)act('sleep',now);
    var f=held?27:21,q=Math.exp(-f*dt),dx=x-x1,dy=y-y1;
    var sx=vx+f*dx,sy=vy+f*dy;
    x=x1+(dx+sx*dt)*q;y=y1+(dy+sy*dt)*q;vx=(vx-f*sx*dt)*q;vy=(vy-f*sy*dt)*q;
    var speed=Math.hypot(vx,vy);
    var aim=speed>34?Math.atan2(vx,vy):0;
    ang+=Math.atan2(Math.sin(aim-ang),Math.cos(aim-ang))*(1-Math.exp(-dt*14));
    var u=clamp((now-start)/(effects[active]||1000),0,.999),r=0,k=0,z=1,mirror=false,img=sheet;
    var breath=Math.sin(now/420);
    switch(active){
      case 'tap':r=1;break;
      case 'copy':r=2;break;
      case 'bubble':r=3;break;
      case 'spin':r=4;mirror=reverse;break;
      case 'dizzy':r=5;break;
      case 'hold':r=6;k=1;break;
      case 'sleep':r=6;k=3;break;
      case 'drag':r=6;k=2;mirror=x1<held.x;break;
      case 'morph':
        r=6;k=4+Math.floor(u*4);
        if(u<.5&&prior)img=prior;
        break;
      default:
        k=(Math.round(ang*4/Math.PI)+8)%8;
        if((k===1||k===7)&&speed>90){mirror=k===7;r=7;k=Math.floor(now/76)%8;}
        break;
    }
    if(r>0&&r<6)k=Math.floor(u*8);
    c.clearRect(0,0,w,h);
    if(active==='idle'||active==='move'){
        spark(w*.17,h*.31,8+breath*1.3,'#edb636');spark(w*.80,h*.68,6-breath,'#ae8ad6');
        spark(w*.83,h*.22,4+breath,'#bcb6af');spark(w*.11,h*.72,3,'#bcb6af');
    }
    c.save();c.translate(x,y+(active==='idle'?breath*2:0));
    var lift=active==='idle'||active==='sleep'?breath*.018:0;
    c.scale((mirror?-1:1)*z*(1-lift),z*(1+lift));
    var tile=img.naturalWidth/8;
    c.drawImage(img,k*tile,r*tile,tile,tile,-side/2,-side/2,side,side);
    c.restore();
}
document.addEventListener('visibilitychange',function(){
    if(document.hidden){cancelAnimationFrame(frame);frame=0;cancel();}
    else if(sheet&&!frame){last=performance.now();frame=requestAnimationFrame(update);}
});
window.addEventListener('resize',resize);
window.addEventListener('blur',cancel);
resize();change(0,true);
})();
