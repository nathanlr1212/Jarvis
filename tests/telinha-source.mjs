import fs from 'node:fs';
import assert from 'node:assert/strict';
import vm from 'node:vm';
const script = fs.readFileSync(new URL('../src/Telinha/web/app.js',import.meta.url),'utf8');
const code = script.slice(script.indexOf('function selectedFrame('));
const video = {readyState:4,videoWidth:1920,videoHeight:1080};
let n=0;
const canvas={getContext(){return {drawImage(el,x,y,width,height){
 assert.equal(el,video);assert.equal(width,1440);assert.equal(height,810);n++;
}}},toDataURL(){return 'data:image/jpeg;base64,/9j/TEST';}};
const track={readyState:'live',muted:false,enabled:true};
const stream={getVideoTracks:()=>[track],getAudioTracks:()=>[]};
video.srcObject=stream;
const messages=[];
const $=id=>nodes[id]??=( {checked:false,value:'basic'} );
const nodes={}, callbacks=[];
const ctx={window:{},$,video,session:{source:123,stream,peers:new Map()},location:{hostname:'127.0.0.1',hash:'#app=test&frames=1'},desktopKey:'test',invitation:null,hosted:false,
 document:{createElement:()=>canvas},profiles:{},URLSearchParams,AbortSignal,clearTimeout(){},setTimeout(fn){callbacks.push(fn);},
 fetch:async(url,opts)=>{assert.equal(url,'/desktop');messages.push(JSON.parse(opts.body));return {ok:true,json:async()=>({})}}};
vm.runInNewContext(code,ctx);
const settle=()=>new Promise(done=>setImmediate(done));
await settle();
assert.equal(messages[0].frame,'/9j/TEST');
assert.equal(n,1);
for (let change of [()=>track.muted=true,()=>{track.muted=false;video.srcObject={}},()=>{video.srcObject=stream;track.readyState='ended'},()=>{track.readyState='live';$('sendFrames').checked=false},()=>ctx.session=null]){
 change();await callbacks.shift()();await settle();
 assert.equal(messages.at(-1).frame,'');assert.equal(n,1);
}
for (let opt of [{invitation:'x'},{hosted:true},{desktopKey:null},{location:{hostname:'example.com'}}]){
 const before=messages.length;
 vm.runInNewContext(code,{...ctx,...opt});await settle();
 assert.equal(messages.length,before);
}
console.log('OK. Selected track, scaling, muted/ended/replaced, disabled, stopped, viewer and non-loopback isolation.');
