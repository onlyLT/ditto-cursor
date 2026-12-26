const vm=require('node:vm'),fs=require('node:fs'),path=require('node:path'),assert=require('node:assert');
const read=src=>fs.readFileSync(path.resolve(__dirname,'../dist/'+src),'utf8');
const noop=()=>{};
let now=4000,frame,id=0,timers=new Map();
const ctx=new Proxy({createLinearGradient:()=>({addColorStop:noop})},{get:(o,p)=>o[p]||noop});
const dom={};
function el(name=''){
 return {name,classList:{toggle:noop,add:noop,remove:noop},dataset:{},style:{},clientWidth:390,clientHeight:844,children:[],open:false,
  getBoundingClientRect(){return {top:648,bottom:115}},setPointerCapture:noop,releasePointerCapture:noop,focus:noop,
  getContext:()=>ctx,toDataURL:()=>'',closest:()=>null,setAttribute(k,v){this[k]=v},append(b){b.parentElement=this;this.children.push(b)},
  querySelector:s=>elem(name+s),querySelectorAll:()=>[],replaceChildren:noop,
  get firstChild(){return elem(name+'canvas')},get lastChild(){return elem(name+'span')},
  addEventListener(k,fn){this['on'+k]=fn}
 };
}
function elem(name){return dom[name]??=el(name)}
const env={console,document:{...el('doc'),body:el(),createElement:el,querySelector:elem},addEventListener:noop,matchMedia:()=>({matches:false}),localStorage:{setItem:noop,getItem:()=>null},
performance:{now:()=>now},requestAnimationFrame:fn=>{frame=fn},setTimeout:(cb,d)=>{timers.set(++id,{cb,due:now+d});return id},clearTimeout:i=>timers.delete(i),feedback:{unlock:noop,play:noop,mute:noop}};
env.window=env;
vm.createContext(env);
for(const f of ['landscape','pixels','forms-a','forms-b','forms-c','actors','app']){
 let code=read(f+'.js');
 if(f==='app')code=code.replace(/\}\)\(\);\s*$/, 'window.state=()=>({mode,spinDir,form,point,press,hasMoved,gesture,hoverKey,contacts,dragging,started,end});})();');
 vm.runInContext(code,env,{filename:f+'.js'});
}
const arena=elem('#arena');
const tick=(ms=16)=>{const end=now+ms;while(now<end){now=Math.min(end,now+16);for(const [i,t] of timers)if(t.due<=now){timers.delete(i);t.cb()}frame(now)}};
const check=want=>{tick();assert.equal(env.state().mode, want)};
function ptr(ev,button=0,id=1,x=195,y=330,type='mouse'){arena['onpointer'+ev]({button,pointerId:id,clientX:x,clientY:y,pointerType:type,preventDefault:noop})}
function click(b){ptr('down',b);ptr('up',b)}
function touch(ev,id,y,x=190){ptr(ev,0,id,x,y,'touch')}
tick();check('move');click(0);check('tap');click(0);check('morph');tick(1100);click(1);check('bubble');click(2);check('copy');
ptr('down');tick(450);check('hold');ptr('move',0,1,350,410);check('drag');ptr('up');check('move');
arena.onwheel({deltaY:100,preventDefault:noop,clientX:195,clientY:370});check('spin');tick(14000);check('sleep');
ptr('move');check('move');for(let i=0;i<7;i++){ptr('move',0,1,140+110*(i%2),355);tick(35)}check('dizzy');
touch('down',1,350);touch('down',2,440);touch('up',1,350);touch('up',2,440);check('copy');
touch('down',1,350);touch('down',2,440);touch('down',3,460);touch('up',1,350);touch('up',2,440);touch('up',3,460);check('bubble');
touch('down',1,350);touch('down',2,440);touch('move',1,351);touch('up',1,351);touch('up',2,440);check('copy');
touch('down',1,350);touch('down',2,440);touch('move',1,372);touch('move',2,462);touch('move',1,374);check('spin');assert.equal(env.state().spinDir,1);touch('up',1,374);touch('up',2,462);
tick(2000);touch('down',1,350);touch('up',1,350);tick(210);touch('down',1,350);touch('up',1,350);check('morph');
assert.equal(Object.keys(env.Forms).length,10);assert.equal(env.Actors.actions.length,10);for(let key in env.Actors.species)for(const [action] of env.Actors.actions)for(let i=0;i<24;i++)env.Actors.draw(ctx,key,action,i/24);
console.log('all sprite/action combinations ok');
