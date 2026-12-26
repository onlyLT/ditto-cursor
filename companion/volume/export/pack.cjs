// Quantize in premultiplied RGBA so antialiased edges and translucent shadows
// keep their appearance over light and dark desktops.
const fs=require('node:fs'),z=require('node:zlib'),path=require('node:path');
const root=path.resolve(__dirname,'..');
const count=256;
function chunk(label,body){
 let out=Buffer.alloc(12+body.length); out.writeUInt32BE(body.length,0);out.write(label,4);body.copy(out,8);
 out.writeUInt32BE(z.crc32(out.subarray(4,-4)),out.length-4);
 return out;
}
function prep(c){
 let alpha=c>>>24;
 return [(c>>>16&255)*alpha/255,(c>>>8&255)*alpha/255,(c&255)*alpha/255,alpha];
}
function save(file,w,h){
 const raw=fs.readFileSync(path.resolve(process.argv[2],file+'.raw'));
 const src=new Uint32Array(raw.buffer,raw.byteOffset,w*h);
 const hist=new Map(),dest=new Uint32Array(w*h);
 const size=168;
 let border=0;
 for(let j=0;j<h;j++)for(let i=0;i<w;i++){
  let off=j*w+i,p=src[off],a=p>>>24;
  let d=Math.min(i%size,j%size,size-1-i%size,size-1-j%size);
  if(d<2&&a>=12)border++;
  if(d<2||a<5)continue;
  dest[off]=p;hist.set(p,(hist.get(p)||0)+1);
 }
 if(border)throw new Error('clipped '+file+' '+border);
 const points=[...hist].map(([c,n])=>({c,p:prep(c),mass:Math.sqrt(n),id:0}));
 function box(data){
  let sum=0,s=[0,0,0,0],t=[0,0,0,0];
  for(let q of data){
   const m=q.mass;sum+=m;
   for(let i=0;i<4;i++){s[i]+=m*q.p[i];t[i]+=m*q.p[i]*q.p[i]}
  }
  const v=s.map((a,i)=>t[i]-a*a/sum);let max=Math.max(...v);
  return {data,sum,score:data.length>1?max:0,axis:v.indexOf(max),color:s.map(x=>x/sum)};
 }
 let boxes=[box(points)];
 while(boxes.length<(count-1)){
  let biggest=0;
  for(let i=1;i<boxes.length;i++)if(boxes[i].score>boxes[biggest].score)biggest=i;
  let {axis:d,sum,data,score}=boxes[biggest];if(!score)break;
  data.sort((a,b)=>a.p[d]-b.p[d]);let n=0,m=0;
  while(m<sum/2&&n<data.length-1)m+=data[n++].mass;
  boxes[biggest]=box(data.slice(0,n));boxes.push(box(data.slice(n)));
 }
 let palette=boxes.map(b=>b.color);
 for(let round=0;round<3;round++){
  let bins=palette.map(()=>[]);
  for(let q of points){
   let best=1e10,id=0;
   const [r,g,b,a]=q.p;
   for(let j=0;j<palette.length;j++){
    const c=palette[j];
    const d=(c[0]-r)**2+(c[1]-g)**2+(c[2]-b)**2+(c[3]-a)**2;
    if(d<best){best=d;id=j}
   }
   bins[id].push(q);q.id=id+1;
  }
  palette=palette.map((c,j)=>bins[j].length?box(bins[j]).color:c);
 }
 const rgb=[0,0,0],alpha=[0];for(let p of palette){
  for(let i=0;i<3;i++)rgb.push(Math.min(255,Math.round(255*p[i]/p[3])));
  alpha.push(Math.round(p[3]));
 }
 const ids=new Map(points.map(q=>[q.c,q.id]));
 const scan=Buffer.alloc((w+1)*h);
 for(let j=0;j<h;j++)for(let i=0;i<w;i++)scan[i+1+j*(w+1)]=ids.get(dest[j*w+i])||0;
 let header=Buffer.alloc(13);header.writeUInt32BE(w);header.writeUInt32BE(h,4);header[8]=8;header[9]=3;
 const png=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),chunk('PLTE',Buffer.from(rgb)),chunk('tRNS',Buffer.from(alpha)),chunk('IDAT',z.deflateSync(scan,{level:9})),chunk('IEND',Buffer.alloc(0))]);
 const target=path.join(root,file+'.png');
 if(process.argv[3]==='--verify'){
  if(!fs.readFileSync(target).equals(png))throw new Error('Atlas differs: '+file);
 }else fs.writeFileSync(target,png);
 console.log(file,points.length,png.length);
 return png.length;
}
let sum=0;
for(let i=0;i<10;i++)sum+=save('v'+i,1344,1344);
console.log('sum',sum);
