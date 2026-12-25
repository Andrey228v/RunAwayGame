const assert=require("node:assert/strict"), fs=require("node:fs"), vm=require("node:vm");
const html=fs.readFileSync(process.argv[2]||"Assets/WebGLTemplates/RunAway/index.html","utf8");
const frames=[], sent=[], w=new EventTarget();
let resumes=0;
class Context extends EventTarget {
  state="suspended";
  async resume(){resumes++;this.state="running";this.dispatchEvent(new Event("statechange"));}
}
const env={canvas:{addEventListener(){},dispatchEvent:e=>sent.push(e.type)},window:w,
  TouchEvent:Event,requestAnimationFrame:f=>frames.push(f),ready:true,paused:false,
  overlay:false,videoActive:false,paymentActive:false,replayActive:false,document:{},
  navigator:{userActivation:{hasBeenActive:false}}};
w.AudioContext=Context;
vm.createContext(env);
vm.runInContext(html.slice(html.indexOf("function installTapBuffer"),html.indexOf("function inspectMobile")),env);
const point={identifier:1,clientX:1,clientY:2};
function emit(type,touches=[],end=point) {
  const event=new Event(type,{cancelable:true});
  Object.defineProperties(event,{target:{value:env.canvas},isTrusted:{value:true},touches:{value:touches},changedTouches:{value:[end]}});
  return w.dispatchEvent(event);
}
const start=()=>emit("touchstart",[point]), tick=()=>frames.splice(0).forEach(f=>f());
start();assert.equal(emit("touchend"),false);tick();assert.deepEqual(sent,[]);tick();
assert.deepEqual(sent,["touchend"]);
start();emit("touchend");vm.runInContext("cancelTap()",env);tick();tick();
assert.deepEqual(sent,["touchend","touchcancel"]);
start();emit("touchstart",[point,{}]);assert.equal(emit("touchend"),true);
start();assert.equal(emit("touchend",[],{...point,clientX:100}),true);
start();tick();tick();assert.equal(emit("touchend"),true);
const restore=env.watchUnityAudio(), ctx=new w.AudioContext();
assert.equal(w.AudioContext,Context);
ctx.resume();assert.equal(resumes,0);
env.overlay=true;emit("pointerup");assert.equal(resumes,0);
env.overlay=false;emit("pointerup");emit("click");assert.equal(resumes,1);
restore();assert.equal(ctx.resume,Context.prototype.resume);
console.log("PASS quick release, pause cancellation, two fingers, drag, hold, first audio gesture and cleanup");

function pointer(type,id=17) {
  const e=new Event(type);
  Object.defineProperties(e,{target:{value:env.canvas},isTrusted:{value:true},
    pointerType:{value:"touch"},isPrimary:{value:true},pointerId:{value:id},
    clientX:{value:point.clientX},clientY:{value:point.clientY}});
  w.dispatchEvent(e);
}
for (const ratio of [1,2,3]) {
  env.devicePixelRatio=ratio;
  sent.length=0;
  const down=()=>{pointer("pointerdown");start();};
  const up=()=>{pointer("pointerup");tick();tick();};
  down();up();
  assert.deepEqual(sent,["touchend"],"recover missing touchend");
  down();pointer("pointerup");emit("touchend");tick();tick();
  assert.equal(sent.length,2,"normal release delivered once");
  down();pointer("pointercancel");up();
  down();emit("touchmove",[{...point,clientX:200}]);up();
  down();emit("touchstart",[point,{}]);up();
  down();pointer("pointerup",18);tick();tick();
  down();pointer("pointerup");vm.runInContext("cancelTap()",env);tick();tick();
  assert.equal(sent.length,2,"no phantom tap");
}
console.log("PASS single release and cancellation at DPR 1, 2, 3");
