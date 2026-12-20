import * as T from 'three';
import {OrbitControls} from 'three/addons/controls/OrbitControls.js';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {GLTFExporter} from 'three/addons/exporters/GLTFExporter.js';
import {RoomEnvironment} from 'three/addons/environments/RoomEnvironment.js';
import catalog from './catalog.json';
const {models:assets,projects}=catalog;
const $=id=>document.getElementById(id);
const labels=['Спаренный','Импульсный','Зенитный','Иглы','Вихрь','Разряд','Веер'],titles=['Корпус','Панели','Полосы','Металл','Оптика'];
import {motion,defaults,materials,ids} from './rig.js';
let saved=ids.map(n=>projects[n]),spec=saved[0]||defaults(0),view,model,mixer,clip,playing=true,dirty=true,time=0,mode=0,quad=false,wire=false,active=0,focus='',history=[],prev=performance.now(),rev=0;
function warn(msg){$('msg').textContent=msg;$('msg').style.display=msg?'block':'none'}
window.addEventListener('error',e=>warn(e.message));window.addEventListener('unhandledrejection',e=>warn(e.reason.message));
const canvas=$('canvas'),renderer=new T.WebGLRenderer({canvas,alpha:true,antialias:true});
renderer.setPixelRatio(Math.min(window.devicePixelRatio,1.5));
renderer.toneMapping=T.ACESFilmicToneMapping;renderer.toneMappingExposure=1.1;
renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFSoftShadowMap;
const scene=new T.Scene(),camera=new T.PerspectiveCamera(33,1,.02,180),controls=new OrbitControls(camera,canvas);
controls.enablePan=false;controls.minDistance=2;controls.maxDistance=11;controls.maxPolarAngle=Math.PI*.94;
controls.addEventListener('change',()=>dirty=true);
const room=new RoomEnvironment(),env=new T.PMREMGenerator(renderer);
scene.environment=env.fromScene(room,.05).texture;scene.environmentIntensity=.68;
room.dispose();env.dispose();
const sun=new T.DirectionalLight(0xfff1de,2.1);
sun.position.set(3,6,3);sun.castShadow=true;sun.shadow.mapSize.set(1024,1024);sun.shadow.bias=-.0002;sun.shadow.normalBias=.006;
Object.assign(sun.shadow.camera,{left:-2.7,right:2.7,top:2.7,bottom:-2.7,near:.15,far:16});sun.shadow.camera.updateProjectionMatrix();scene.add(sun);
const rim=new T.DirectionalLight(0x9cebff,2.6);rim.position.set(-2,3,-4);scene.add(rim);
const floor=new T.Mesh(new T.PlaneGeometry(18,18),new T.ShadowMaterial({opacity:.5}));floor.rotation.x=-Math.PI*.5;floor.position.y=-.005;floor.receiveShadow=true;scene.add(floor);
const grid=new T.GridHelper(12,48,0x557185,0x445c72);grid.material.opacity=.18;grid.material.transparent=true;grid.position.y=-.01;scene.add(grid);
const cellCams=[[0,.001,4],[4,.001,0],[0,4,.0001],[3,2,4]].map((v,i)=>{
 const c=new T.OrthographicCamera(-2,2,1.7,-1.7,.01,50);
 c.position.set(...v).add(new T.Vector3(0,.52,0));c.lookAt(0,.52,0);return c;
});
function resetView(){
 camera.position.set(4.42,2.98,4.78);controls.target.set(.50,.45,0);controls.update();dirty=true
}
resetView();
function sizing(){
 const w=canvas.clientWidth,h=canvas.clientHeight;if(!w||!h)return;
 renderer.setSize(w,h,false);camera.aspect=w/h;camera.zoom=Math.min(1,camera.aspect/.97);camera.updateProjectionMatrix();dirty=true
}
new ResizeObserver(sizing).observe(canvas);sizing();
const display=new T.Group();scene.add(display);
function paint(){
 const w=canvas.clientWidth,h=canvas.clientHeight;
 const high=controls.getPolarAngle()>Math.PI/2+.03;
 grid.visible=floor.visible=!quad&&!high;
 renderer.setScissorTest(false);renderer.setViewport(0,0,w,h);renderer.clear();
 if(quad){
   renderer.setScissorTest(true);
   const size=w/2,height=(h-235)*.5;
   cellCams.forEach((c,i)=>{
    const x=(i%2)*size,y=99+(i<2?height:0),s=Math.max(1.63,2.38*height/size),u=s*size/height;
    Object.assign(c,{left:-u,right:u,top:s,bottom:-s});c.updateProjectionMatrix();
    renderer.setViewport(x,y,size,height);renderer.setScissor(x,y,size,height);renderer.render(scene,c);
   });
 }else renderer.render(scene,camera);
 dirty=false;
}
function draw(now){
 const dt=Math.min(.09,(now-prev)/1000);prev=now;
 if(playing&&clip&&mixer){time=(time+dt)%clip.duration;sync()}
 if(dirty)paint();requestAnimationFrame(draw)
}
requestAnimationFrame(draw);
function sync(){
 const duration=clip?.duration||4;
 $('seek').max=duration;$('seek').value=time;$('sec').textContent=time.toFixed(2)+' / '+duration.toFixed(1)+' с';
 mixer?.setTime(time);dirty=true;
}
function play(go){playing=go;$('play').textContent=go?'Ⅱ Пауза':'▷ Старт';$('play').classList.toggle('active',go)}
const rad=T.MathUtils.degToRad;
function updateClip(){
 if(mixer){mixer.stopAllAction();mixer.uncacheRoot(model);mixer=null}
 if(spec.n>=0)clip=motion(model,spec);
 if(clip){mixer=new T.AnimationMixer(model);mixer.clipAction(clip).play()}
 $('play').disabled=$('seek').disabled=!clip;
 if(!clip)play(false);sync()
}
function style(){
 if(!model)return;
 model.traverse(o=>{
   if(!o.isMesh)return;
   let selected=!focus;
   for(let p=o;p;p=p.parent)if(p.name===focus)selected=true;
   for(const mat of [o.material].flat()){
    const k=materials.indexOf(mat.name);
    mat.wireframe=wire;
    if(spec.n>=0&&k>=0){mat.color.set(spec.palette[k]);if(k===4)mat.emissive.copy(mat.color).multiplyScalar(.77)}
    if(!mat.userData.base)mat.userData.base=mat.color.getHex();
    if(spec.n<0)mat.color.setHex(mat.userData.base);
    if(!selected)mat.color.multiplyScalar(.18)
   }
 });
 dirty=true
}
function ui(){
 for(const id of ['yaw','pitch','travel']){
   $(id).disabled=spec.n<0;$(id).value=spec[id];$(id+'Val').textContent=spec[id]+(id==='travel'?' см':'°')
 }
 $('undo').disabled=!history.length||spec.n<0;$('save').disabled=$('tint').disabled=spec.n<0;
 $('swatches').replaceChildren(...spec.palette.map((t,i)=>{
   const b=document.createElement('button');b.style.background=t;b.className='swatch'+(active===i?' active':'');b.title=titles[i];b.disabled=spec.n<0;
   b.onclick=()=>{active=i;ui()};return b
 }));
 $('tint').value=spec.palette[active];$('mat').textContent=titles[active];$('tone').textContent=spec.palette[active].toUpperCase();
 if(spec.n>=0){recent[Number(spec.n>=3)]=spec.n;side(spec.n>=3)}
 Array.from($('library').children).forEach((el,i)=>el.classList.toggle('active',spec.n===i));
 $('parts').replaceChildren();
 for(const [name,title] of Object.entries({base:'Основание',yaw:'Поворот',elevation:'Орудие',recoil0:'Откат 01',recoil1:'Откат 02'})){
    if(!model?.getObjectByName(name))continue;
    const b=document.createElement('button');b.textContent=title;b.className=name===focus?'active':'';
    b.onclick=()=>{focus=name===focus?'':name;style();ui()};$('parts').append(b)
 }
}
function note(){
 if(spec.n<0)return;history.push(structuredClone(spec));if(history.length>48)history.shift()
}
function apply(){ui();style();updateClip()}
for(const id of ['yaw','pitch','travel','tint']){
 const input=$(id);let editing=false;
 input.oninput=()=>{
   if(!editing){note();editing=true}
   if(id==='tint')spec.palette[active]=input.value;
   else spec[id]=Number(input.value);
   apply()
 };
 input.onchange=()=>editing=false;
}
$('undo').onclick=()=>{if(history.length){spec=history.pop();apply()}};
$('reset').onclick=()=>{if(spec.n>=0){note();spec=defaults(spec.n);focus='';apply()}resetView()};
$('play').onclick=()=>play(!playing);
$('seek').oninput=e=>{play(false);time=Number(e.target.value);sync()};
$('wire').onclick=()=>{wire=!wire;$('wire').classList.toggle('active',wire);style()};
$('quad').onclick=()=>{quad=!quad;$('quad').classList.toggle('active',quad);controls.enabled=!quad;dirty=true;$('tips').textContent=quad?'Профиль  /  спереди  /  сверху  /  изометрия':'Тяни мышью, чтобы повернуть · Колесо меняет масштаб'};
$('cam').onclick=()=>{if(quad)$('quad').click();resetView()};
function dispose(){
  mixer?.stopAllAction();mixer=null;
  model?.traverse(o=>{if(o.isMesh){o.geometry.dispose();for(const m of [o.material].flat()){for(const t of Object.values(m))if(t?.isTexture)t.dispose();m.dispose()}}});
  display.clear();focus='';clip=null
}
async function load(s,data,title){
 const version=++rev;warn('');
 try{
   const external=s.n<0;
   if(!data)data=Uint8Array.from(atob(assets[ids[s.n]]),c=>c.charCodeAt(0)).buffer;
   if(data.byteLength>24*1024*1024)throw Error('Максимальный размер файла 24 МБ');
   const head=new DataView(data);
   if(head.getUint32(0,true)!==0x46546c67)throw Error('Ожидается модель GLB');
   const tree=JSON.parse(new TextDecoder().decode(new Uint8Array(data,20,head.getUint32(12,true))));
   if([...(tree.images||[]),...(tree.buffers||[])].some(x=>x.uri)||tree.extensionsRequired?.length)throw Error('Нужен самодостаточный GLB без внешних ссылок и обязательных расширений');
   const obj=await new GLTFLoader().parseAsync(data,'');
   if(version!==rev)return;
   if(spec.n>=0&&model)saved[spec.n]=structuredClone(spec);
   dispose();spec=s;history=[];time=0;model=obj.scene;display.add(model);clip=obj.animations[0]||null;
   let tris=0,count=0;
   model.traverse(o=>{if(!o.isMesh)return;o.castShadow=true;o.receiveShadow=true;
    o.material=Array.isArray(o.material)?o.material.map(m=>m.clone()):o.material.clone();
    count++;tris+=(o.geometry.index?.count||o.geometry.attributes.position.count)/3});
   const box=new T.Box3().setFromObject(model),center=box.getCenter(new T.Vector3()),d=box.getSize(new T.Vector3());
   const scale=external?2.45/Math.max(.0001,d.x,d.y,d.z):1;
   display.scale.setScalar(scale);display.position.set(external?-center.x*scale:0,-box.min.y*scale,external?-center.z*scale:0);
   $('count').textContent=count;$('tris').textContent=Math.round(tris);
   $('title').textContent=external?title:labels[spec.n];$('code').textContent=external?'GLB  /  ПРОСМОТР':(spec.n>=3?'КОЛЛЕКТИВ':'ДОМИНИОН')+'   /   '+ids[spec.n];
   $('state').textContent=external?'ЛОКАЛЬНАЯ МОДЕЛЬ':'МОДЕЛЬ ЗАГРУЖЕНА';$('export').disabled=external;
   resetView();if(external){controls.target.set(0,d.y*scale/2,0);controls.update()}
   play(true);apply();
 }catch(e){warn(e.message)}
}
function side(east){
 $('west').classList.toggle('active',!east);$('east').classList.toggle('active',east);
 Array.from($('library').children).forEach((el,i)=>el.hidden=(i>=3)!==east);
}
const recent=[0,3];
function switchSide(east){
 const next=recent[Number(east)];
 if(spec.n!==next)load(saved[next]||defaults(next));
}
$('west').onclick=()=>switchSide(false);
$('east').onclick=()=>switchSide(true);
const icon=i=>'<svg width="48" height="38" viewBox="0 0 64 41" fill="currentColor"><path opacity=".5" d="M5 33h32v4H5zM10 26h22v6H10z"/><path d="M1 22l6-10h18l7 5v10H1z"/><path fill="#f98642" d="M8 16h4v11H8z"/>'+['<path d="M29 19l30-8 1 4-31 8zm0-6L57 5l1 4-29 8z"/>','<path d="M28 17l30-10 3 6-32 10z"/>','<path d="M24 13l19-9 7 15-18 7z"/><path fill="#f98642" d="M41 5l2-1 7 15-2 1z"/>','<path d="M25 14L60 5v4l-35 9zm0 7 35-8v4l-35 9"/>','<path d="M25 13h21v15H25zM48 11h5v19h-5z"/>','<path d="M25 15l37-9v5l-37 10zM25 23l37-9v2l-37 10z"/>','<path d="M23 15l19-5 5 15-19 6zm6 1V2h4v13zm9-2V0h4v14z"/>'][i]+'</svg>';
ids.forEach((code,n)=>{
 const b=document.createElement('button');b.className='model';b.innerHTML=(n>=3?icon(n).replaceAll('#f98642','#45edce'):icon(n))+'<span>'+labels[n]+'<small>'+code+'</small></span>';
 b.onclick=()=>{if(spec.n!==n)load(saved[n]||defaults(n))};$('library').append(b)
});
function save(name,blob){const url=URL.createObjectURL(blob),a=document.createElement('a');a.href=url;a.download=name;a.click();setTimeout(()=>URL.revokeObjectURL(url),4000)}
$('save').onclick=()=>save(ids[spec.n]+'.json',new Blob([JSON.stringify(spec,null,2)],{type:'application/json'}));
$('open').onclick=()=>$('file').click();
$('file').onchange=async e=>{
 const file=e.target.files[0];e.target.value='';if(!file)return;
 try{
  if(file.size>24*1024*1024)throw Error('Файл слишком большой');
  if(file.name.toLowerCase().endsWith('.glb'))return load(defaults(-1),await file.arrayBuffer(),file.name.slice(0,35));
  const s=JSON.parse(await file.text());
  if(s.schema!==1||!Number.isInteger(s.n)||s.n<0||s.n>=ids.length||!Array.isArray(s.palette)||s.palette.length!==5||!s.palette.every(v=>/^#[0-9a-f]{6}$/i.test(v))||!['yaw','pitch','travel'].every(k=>Number.isFinite(s[k])&&s[k]>=Number($(k).min)&&s[k]<=Number($(k).max)))throw Error('Неизвестный формат проекта');
  await load(s)
 }catch(e){warn(e.message)}
};
$('export').onclick=async()=>{
 if(!model||spec.n<0)return;
 const name=ids[spec.n],old=focus;focus='';style();
 const frameTime=time; mixer?.stopAllAction();const copy=model.clone(true);copy.traverse(o=>{if(o.isMesh){o.material=o.material.clone();delete o.material.userData.base}});
 focus=old;style();mixer?.clipAction(clip).play();time=frameTime;sync();
 try{
  const data=await new GLTFExporter().parseAsync(copy,{binary:true,animations:[clip],trs:true});
  save(name+'-atelier.glb',new Blob([data],{type:'model/gltf-binary'}));$('state').textContent='GLB СОХРАНЁН';
 }catch(e){warn(e.message)}
};
load(spec);