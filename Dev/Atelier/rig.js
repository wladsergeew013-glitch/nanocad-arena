import * as T from 'three';
export const ids=['D12','C9','P8','K2','K4','K7','K8'],materials=['ocean','ice','copper','iron','sensor'];
export const defaults=n=>({schema:1,n,yaw:0,pitch:6,travel:10,palette:n>=3?['#146379','#a7dfe3','#12c8af','#142338','#70ffec']:['#375e83','#aeced4','#ff762b','#192837','#33f8df']});
const rad=T.MathUtils.degToRad;
export function motion(model,spec){
 const keys=Array.from({length:121},(_,i)=>i/30),tracks=[];
 for(const node of ['yaw','elevation','recoil0','recoil1']){
   const o=model.getObjectByName(node);if(!o)continue;
   if(node.startsWith('recoil')){
     const frames=keys.flatMap(t=>{
       const u=(t%2)-(node==='recoil0'?.63:.91),pulse=Math.max(0,1-Math.abs(u)*(u<0?23:3.2));
       return [o.position.x-pulse*spec.travel/100,o.position.y,o.position.z]
     });
     tracks.push(new T.VectorKeyframeTrack(node+'.position',keys,frames));
   }else{
     const frames=keys.flatMap(t=>{
       const a=rad(node==='yaw'?spec.yaw+33*Math.sin(Math.PI*t*.5):spec.pitch+5*Math.sin(Math.PI*t));
       return [0,node==='yaw'?Math.sin(a/2):0,node==='yaw'?0:Math.sin(a/2),Math.cos(a/2)]
     });
     tracks.push(new T.QuaternionKeyframeTrack(node+'.quaternion',keys,frames));
   }
 }
 return new T.AnimationClip('Осмотр',4,tracks)
}
