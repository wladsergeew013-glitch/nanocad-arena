// Optional Node.js test. Evaluate only the reviewed functions from this checkout.
// User replays are kept as data and are never loaded as scripts.
'use strict';
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const assert=require('node:assert/strict');
const read=f=>fs.readFileSync(path.resolve(__dirname,f),'utf8');
const review=read('../../Intercept/assets/review.html');
const [,version]=read('../../Intercept/Gameplay.props').match(/<Version>([\d.]+)<\/Version>/);
const checklist=read(`Intercept-${version}.html`);
function extract(source,start,stop){
 const i=source.indexOf(start),j=source.indexOf(stop,i);
 assert(i>=0&&j>i,'Missing template section '+start);
 return source.slice(i,j);
}
// A duplicate identifier would overwrite an earlier answer in the exported review.
const reviewData=vm.createContext({});
vm.runInContext(extract(checklist,'const sections=','const $=')+'globalThis.groups=sections;',reviewData);
const questions=reviewData.groups.flatMap(group=>group[2]);
assert(questions.length>0);
assert(questions.every(q=>q.length===5&&q.every(field=>typeof field==='string'&&field.trim())));
assert.equal(new Set(questions.map(q=>q[0])).size,questions.length);
assert(checklist.includes("const key='intercept.review."+version.replaceAll('.','')+".'"));
assert(checklist.includes("a.download='Intercept-"+version+"-'"));
console.log(questions.length+' unique review questions for '+version);
const scope=vm.createContext({});
vm.runInContext(extract(review,'function reinforcementTopic','const arrivals='),scope);
for(const [id,title] of [[3,'Логистика'],[18,'Резерв'],[19,'Синхронизация'],[20,'Автоматика'],[0,'Пополнение']]){
 assert.equal(scope.reinforcementTopic(id),title);
}
assert(review.includes('+reinforcementTopic(topic)+'));
for(const [source,end] of [[review,'const aidTotal='],[checklist,'function addHeat']]){
 const ctx=vm.createContext({});
 vm.runInContext(extract(source,'const emptyAid=',end)+'globalThis.stats=emptyAid();',ctx);
 ctx.addAid(ctx.stats,{aidLog:[[127,-1,-1,0],[127,-1,126,1800],[0,1,-1,0],[0,1,127,900]]});
 assert.equal(ctx.stats.saved,2);assert.equal(ctx.stats.player,1);
 for(const entry of [[128,1,1,0],[1,-1,128,0],[1,1,-3,0]]){
  assert.throws(()=>ctx.addAid(ctx.stats,{aidLog:[entry]}));
 }
}
const ctx=vm.createContext({});
vm.runInContext(extract(checklist,'const views=','const clockOf='),ctx);
const data={version,arena:'Порт 17',host:'Benchmark',durationSeconds:100,lost:0,
 groups:{},squads:[[5,64,59,1,2,2],[5,64,64,0,0,0]]};
assert.equal(ctx.cleanReport(data).squads[1][1],64);
assert.throws(()=>ctx.cleanReport({...data,squads:[[5,65,65,0,0,0],data.squads[1]]}));
assert.throws(()=>ctx.cleanReport({...data,squads:[[5,64,60,0,0,0],data.squads[1]]}));
console.log('PASS 128 participants, aid events, manpower topics and checklist import');
