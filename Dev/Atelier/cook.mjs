// Bake only geometry and sampled joint matrices. No modelling code runs in the game.
import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
import * as T from 'three';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {motion,defaults,materials,ids} from './rig.js';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const chunk=[];
function write(method,bytes,n){const b=Buffer.alloc(bytes); b[method](n); chunk.push(b)}
const u=n=>write('writeUInt32LE',4,n),f=n=>{if(!Number.isFinite(n))throw Error('Non-finite vertex');write('writeFloatLE',4,n)};
const names=['base','yaw','elevation','recoil0','recoil1'];
// Bake a second representation for real-time mounts. A CAD face must be
// convex. Merge only adjacent, coplanar faces on the same articulated part.
// Never fan across a bore, over an edge or between two moving groups.
function panels(points,faces){
 const out=[],open=new Map(),key=(a,b)=>a*65536+b;
 const at=i=>points[i][1];
 for(const [a,b,c,tint] of faces){
   const normal=new T.Triangle(at(a),at(b),at(c)).getNormal(new T.Vector3());
   if(normal.lengthSq()<.9)continue;
   let ids=[a,b,c];
   for(let i=0;i<ids.length;i++){
     const x=ids[i],y=ids[(i+1)%ids.length],prev=open.get(key(y,x));
     if(!prev||prev.tint!==tint||normal.dot(prev.normal)<.9999999)continue;
     const j=prev.ids.indexOf(y);
     const turn=(arr,k)=>arr.slice(k).concat(arr.slice(0,k));
     const test=turn(ids,i+1).concat(turn(prev.ids,j+1).slice(1,-1));
     if(test.length>16||new Set(test).size!==test.length)continue;
     if(!test.every((v,k)=>{
       const left=at(test[(k+test.length-1)%test.length]),right=at(test[(k+1)%test.length]);
       return new T.Triangle(left,at(v),right).getNormal(new T.Vector3()).dot(normal)>.99999;
     }))continue;
     for(let k=0;k<prev.ids.length;k++)open.delete(key(prev.ids[k],prev.ids[(k+1)%prev.ids.length]));
     prev.ids=null;ids=test;i=-1;
   }
   const panel={ids,tint,normal};
   for(let k=0;k<ids.length;k++)open.set(key(ids[k],ids[(k+1)%ids.length]),panel);
   out.push(panel);
 }
 return out.filter(row=>row.ids);
}
u(0x33474349); u(ids.length);
for (const [i,id] of ids.entries()){
 const spec=defaults(i),file='models/'+id+'.json';
 if(fs.existsSync(file)){
    const edits=JSON.parse(fs.readFileSync(file,'utf8'));
    if(edits.schema!==1||edits.n!==i||!Array.isArray(edits.palette)||edits.palette.length!==5||!edits.palette.every(x=>/^#[0-9a-f]{6}$/i.test(x)))throw Error('Bad profile '+file);
    for(const [key,min,max] of [['yaw',-150,150],['pitch',0,32],['travel',0,16]]){
      if(!Number.isFinite(edits[key])||edits[key]<min||edits[key]>max)throw Error('Range '+key);
      spec[key]=edits[key];
    }
    spec.palette=edits.palette;
 }
 const data=Uint8Array.from(fs.readFileSync('models/'+id+'.glb'));
 const {scene}=await new GLTFLoader().parseAsync(data.buffer,'');
 const groups=names.map(n=>scene.getObjectByName(n)).filter(Boolean);
 const points=[],faces=[],seen=new Map();
 scene.updateMatrixWorld(true);
 scene.traverse(o=>{
  if(!o.isMesh)return;
  let p=o;while(p&&!groups.includes(p))p=p.parent;
  if(!p||Array.isArray(o.material))throw Error('Expected named group and one material per part');
  const index=groups.indexOf(p);
  const local=p.matrixWorld.clone().invert().multiply(o.matrixWorld);
  const k=materials.indexOf(o.material.name);
  if(k<0)throw Error('Unknown material '+o.material.name);
  const tint=parseInt(spec.palette[k].slice(1),16)+(k===4?0x1000000:0);
  const {index:idx,attributes:{position}}=o.geometry;
  const point=j=>{
    const v=new T.Vector3().fromBufferAttribute(position,idx?idx.getX(j):j).applyMatrix4(local);
    const key=[index,...v.toArray()].join();
    if(!seen.has(key)){seen.set(key,points.length);points.push([index,v])}
    return seen.get(key);
  };
  for(let j=0;j<(idx?.count??position.count);j+=3)faces.push([point(j),point(j+1),point(j+2),tint]);
 });
 if(points.length>1024||faces.length<10||faces.length>5000)throw Error('Model budget '+id);
 u(groups.length);u(points.length);u(faces.length);
 for(const [index,v] of points){u(index);f(v.x);f(v.y);f(v.z)}
 for(const face of faces)face.forEach(u);
 // Neutral transforms are independent of the inspection animation. The
 // elevation bearing is the origin of the firing axes, glTF Y becomes Z.
 if(groups.length!==(['C9','K4','K7'].includes(id)?4:5)||groups.some((g,j)=>g.name!==names[j]))throw Error('Missing firing joint '+id);
 const origin=groups[2].getWorldPosition(new T.Vector3());
 const rest=points.map(([group,v])=>{
   const t=v.clone().applyMatrix4(groups[group].matrixWorld).sub(origin);
   return [group,new T.Vector3(t.x,-t.z,t.y)];
 });
 const plates=panels(rest,faces);
 if(plates.length>460)throw Error('Panel budget '+id);
 const area=(ids)=>ids.slice(2).reduce((a,k,i)=>a+new T.Triangle(rest[ids[0]][1],rest[ids[i+1]][1],rest[k][1]).getArea(),0);
 if(Math.abs(plates.reduce((a,p)=>a+area(p.ids),0)-faces.reduce((a,p)=>a+area(p.slice(0,3)),0))>1e-5)throw Error('Coverage '+id);
 console.log(id,plates.length,'convex panels');
 for(const [,p] of rest){f(p.x);f(p.y);f(p.z)}
 f(spec.travel/100);
 u(plates.length);
 for(const {ids,tint} of plates){u(tint);u(ids.length);ids.forEach(u)}
 const mixer=new T.AnimationMixer(scene);
 mixer.clipAction(motion(scene,spec)).play();
 for(let frame=0;frame<120;frame++){
   mixer.setTime(frame/30);scene.updateMatrixWorld(true);
   for(const g of groups){
     const m=g.matrixWorld.elements;
     // From glTF Y-up to game Z-up, a right-handed basis.
     for(const axis of [0,2,1])for(let n=0;n<16;n+=4)f((axis===2?-1:1)*m[axis+n]);
   }
 }
 console.log(id,points.length,faces.length,groups.length);
}
fs.writeFileSync('../../Intercept/assets/gallery.mesh',Buffer.concat(chunk));
