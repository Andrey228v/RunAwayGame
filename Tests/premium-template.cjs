// Exercise the actual Unity WebGL template and .jslib bridge without opening the SDK or spending currency.
const vm = require("node:vm");
const fs = require("node:fs");
const assert = require("node:assert/strict");
const html = fs.readFileSync(process.argv[2]||"Assets/WebGLTemplates/RunAway/index.html","utf8")
  // Exercise the post-activation path in memory only. premium.cjs also checks the shipped gate.
  .replace("const salesEnabled = false;", "const salesEnabled = true;")
  .replace(/const runCounterId = \d+;/,"const runCounterId = 123;");
const bridge = fs.readFileSync("Assets/Plugins/WebGL/RunAway.jslib","utf8");
const events={}, callbacks={}, messages=[], orders=[], lib={};
const listen=(type,fn)=>{(events[type]??=[]).push(fn)};
const emit=type=>events[type].forEach(fn=>fn());
let finish, count=0;
let clock=0, full, rewarded;
const goals=[];
const sdk={
  environment:{payload:'hold41',i18n:{lang:'tr'}},
  adv:{
    showFullscreenAdv:({callbacks})=>{full=callbacks},
    showRewardedVideo:({callbacks})=>{rewarded=callbacks}
  },
  on:(type,fn)=>callbacks[type]=fn,
  getPlayer:async()=>null, features:{LoadingAPI:{ready(){}}},
  getPayments:async()=>({
    getCatalog:async()=>[{id:"solar_knight",price:"49 YAN"}],
    getPurchases:async()=>orders,
    purchase:({id})=>new Promise(resolve=>{
      count++;
      finish=()=>{const p={productID:id,purchaseToken:"simulated"};orders.push(p);resolve(p)};
    })
  })
};
let locks=0;
const page={
  performance:{now:()=>clock},UTF8ToString:value=>value,ym:(...args)=>goals.push(args),
  console,URLSearchParams,location:{hostname:"test.invalid",search:"?payload=hold41"},navigator:{language:"ru"},
  queueMicrotask,setTimeout:(fn,ms)=>setTimeout(fn,ms).unref(),clearTimeout,
  addEventListener:listen,dispatchEvent:event=>emit(event.type),Event,
  YaGames:{init:async()=>sdk}, LibraryManager:{library:lib},mergeInto:Object.assign,
  document:{querySelector:()=>({remove(){},focus(){},requestPointerLock(){locks++}}),documentElement:{},hasFocus:()=>true,
    addEventListener:listen,createElement:()=>({}),head:{appendChild:s=>s.onload()}},
  createUnityInstance:async()=>({SendMessage:(target,method,data)=>messages.push([target,method,data])})
};
page.window=page;
vm.createContext(page);
for(const [,script] of html.matchAll(/<script>([\s\S]*?)<\/script>/g))vm.runInContext(script,page);
vm.runInContext(bridge,page);
const tick=()=>new Promise(resolve=>setImmediate(resolve));
const latest=()=>JSON.parse(messages.filter(x=>x[1]==="PremiumResult").at(-1)[2]);
const pauses=()=>messages.filter(x=>x[1]==="SetPlatformPause").map(x=>x[2]);
(async()=>{
  await tick();lib.RunAwayReady();await tick();
  assert.equal(lib.RunAwayLanguage(),2);
  assert.match(page.document.title,/^Kolay Obby/);
  for (const [locale,id] of [["tr-TR",2],[" TR_tr ",2],[undefined,2],["ru",0],["en",1],["fr",1],["tr",2]]) {
    page.locale=locale;
    vm.runInContext("setLocale(locale)",page);
    assert.equal(lib.RunAwayLanguage(),id);
  }
  console.log("PASS SDK Turkish over Russian browser, regional codes, missing locale and fallback");
  const canvas=vm.runInContext("canvas",page);
  const mouse=(button,isTrusted=true,target=canvas)=>events.pointerdown.forEach(fn=>
    fn({button,isTrusted,target,pointerType:"mouse",stopImmediatePropagation(){}}));
  canvas.requestPointerLock();
  mouse(0);mouse(2,false);mouse(2,true,{});canvas.requestPointerLock();
  assert.equal(locks,0);
  mouse(2);canvas.requestPointerLock();canvas.requestPointerLock();
  assert.equal(locks,1);
  mouse(2);emit("blur");emit("focus");canvas.requestPointerLock();
  assert.equal(locks,1);
  assert.deepEqual(pauses(),["1","0"]);
  messages.splice(-2);
  console.log("PASS no auto-lock, trusted canvas RMB, single-use lock, focus reset");
  let prevented=0, mobilePanel;
  for(const cancelable of [true,false])
    page.keepTouch({type:"touchstart",cancelable,preventDefault(){prevented++}});
  assert.equal(prevented,1);
  assert.equal(lib.RunAwayInspectTouch(),0);
  page.document.body={appendChild:el=>mobilePanel=el};
  page.document.createElement=()=>({style:{}});
  Object.assign(page,{innerWidth:814,innerHeight:370,devicePixelRatio:2});
  Object.assign(canvas,{width:1221,height:555,getBoundingClientRect:()=>({width:page.innerWidth,height:page.innerHeight})});
  page.inspectMobile();
  assert.equal(lib.RunAwayInspectTouch(),1);
  lib.RunAwayPose(0,0,0,350,10,5);
  lib.RunAwayPose(3,2,4,10,10,5);
  assert.match(mobilePanel.textContent,/CSS 814x370 GL 1221x555/);
  assert.match(mobilePanel.textContent,/move 5.0 dY 2.0/);
  assert.match(mobilePanel.textContent,/turn 20/);
  Object.assign(page,{innerWidth:623,innerHeight:375});
  Object.assign(canvas,{width:623,height:375});
  lib.RunAwayPose(3,0,4,10,10,5);
  assert.match(mobilePanel.textContent,/CSS 623x375 GL 623x375/);
  delete page.runAwayPose;
  console.log("PASS mobile viewport resize, gesture cancellation, diagnostic opt-in, movement and yaw");
  page.document.activeElement=canvas;
  const tab={isTrusted:true,key:"Tab",code:"Tab",preventDefault(){this.prevented=true}};
  const keydown=e=>events.keydown.forEach(fn=>fn(e));
  keydown(tab);keydown({...tab,repeat:true});
  assert.equal(tab.prevented,true);
  assert.equal(lib.RunAwayConsumeTab(),1);
  assert.equal(lib.RunAwayConsumeTab(),0);
  canvas.requestPointerLock();assert.equal(locks,2);
  keydown({...tab,ctrlKey:true});
  assert.equal(lib.RunAwayConsumeTab(),0);
  events.keyup.forEach(fn=>fn(tab));
  assert.equal(latest().prices[1],"49 YAN");
  lib.RunAwayPremium(1);lib.RunAwayPremium(1);await tick();
  assert.equal(count,1);assert.deepEqual(pauses(),["1"]);
  callbacks.game_api_pause();emit("blur");finish();await tick();
  assert.equal(latest().owned,2);assert.equal(latest().purchased,1);
  callbacks.game_api_resume();assert.deepEqual(pauses(),["1"]);
  emit("focus");assert.deepEqual(pauses(),["1","0"]);
  lib.RunAwayPremium(-1);await tick();assert.equal(latest().owned,2);assert.equal(latest().purchased,-1);
  const replays=()=>messages.filter(x=>x[1]==="ReplayReady").length;
  assert.equal(lib.RunAwayReplay(),0);
  clock=180001;
  assert.equal(lib.RunAwayReplay(),1);assert.equal(lib.RunAwayReplay(),0);await tick();
  full.onOpen();assert.equal(pauses().at(-1),"1");
  full.onError();full.onClose(false);assert.equal(replays(),1);assert.equal(pauses().at(-1),"0");
  assert.equal(lib.RunAwayReplay(),0);
  clock+=190000;lib.RunAwayShowVideo("rental");await tick();
  rewarded.onOpen();rewarded.onRewarded();rewarded.onRewarded();rewarded.onClose();
  assert.equal(lib.RunAwayReplay(),0);
  clock+=180001;assert.equal(lib.RunAwayReplay(),1);await tick();
  full.onOpen();full.onClose(true);assert.equal(replays(),2);
  const hits=name=>goals.filter(g=>g[1]==="reachGoal" && g[2]===name).map(g=>g[3][name]);
  assert.equal(goals[0][1],"init");
  assert.equal(hits("purchaseStart").length,1);
  assert.equal(hits("purchaseSuccess").length,1);
  assert.equal(hits("restoreResult").length,1);
  assert.deepEqual(hits("adRequest").map(p=>p.placement),["replay","rental","replay"]);
  assert.equal(hits("adReward").length,1);
  assert.equal(hits("adError").length,1);
  assert.equal(hits("adClose").length,2);
  // Missing close/error after open. Elapsed time alone must never resume an ad.
  const scheduled=new Map(), timer=page.setTimeout, cancelTimer=page.clearTimeout;
  page.setTimeout=(fn,ms)=>{ const token={fn,ms};scheduled.set(token,ms);return token; };
  page.clearTimeout=id=>scheduled.delete(id);
  const fire=ms=>{
    const token=[...scheduled.keys()].find(t=>t.ms===ms);
    assert.ok(token,"timer "+ms);scheduled.delete(token);token.fn();
  };
  const results=()=>messages.filter(m=>m[1]==="VideoResult").map(m=>m[2]);
  const start=results().length;
  lib.RunAwayShowVideo("shop");await tick();
  callbacks.game_api_pause();rewarded.onOpen();
  const stale=rewarded;
  clock+=200000;
  assert.equal(scheduled.size,0);
  callbacks.game_api_resume();callbacks.game_api_pause();
  assert.equal(scheduled.size,0);
  emit("blur");callbacks.game_api_resume();fire(2000);
  assert.equal(pauses().at(-1),"1");
  emit("focus");assert.equal(pauses().at(-1),"0");
  assert.deepEqual(results().slice(start),["error"]);
  lib.RunAwayShowVideo("doubleGold");await tick();rewarded.onOpen();
  stale.onRewarded();stale.onClose();
  assert.equal(pauses().at(-1),"1");
  callbacks.game_api_pause();callbacks.game_api_resume();
  rewarded.onRewarded();rewarded.onRewarded();rewarded.onClose();
  assert.deepEqual(results().slice(start),["error","reward","cancel"]);
  assert.equal(scheduled.size,0);
  lib.RunAwayShowVideo("skip");await tick();fire(30000);
  assert.equal(results().at(-1),"error");
  lib.RunAwayShowVideo("shop");await tick();rewarded.onOpen();
  const tap=trusted=>events.pointerdown.forEach(fn=>fn({target:canvas,isTrusted:trusted,stopImmediatePropagation(){}}));
  clock+=6000;tap(false);assert.equal(pauses().at(-1),"1");
  tap(true);assert.equal(pauses().at(-1),"0");
  clock+=180001;assert.equal(lib.RunAwayReplay(),1);await tick();
  full.onOpen();callbacks.game_api_pause();callbacks.game_api_resume();fire(2000);
  full.onClose(true);assert.equal(replays(),3);assert.equal(pauses().at(-1),"0");
  const status={};page.document.getElementById=()=>status;
  vm.runInContext("notice(0)",page);assert.equal(status.hidden,false);
  fire(2400);assert.equal(status.hidden,true);
  vm.runInContext("notice(0)",page);assert.equal(status.hidden,true);
  vm.runInContext("notice(null);notice(0);notice(4)",page);
  assert.equal(scheduled.size,0);assert.equal(status.hidden,false);
  page.setTimeout=timer;page.clearTimeout=cancelTimer;
  console.log("PASS missing callbacks, late rewards, overlay/focus races, replay and save notice");
  const reach=(name,n)=>lib.RunAwayTrack(name,n-1,n,3,45200,+(name==="stageSkip"),0,"");
  reach("runStart",0);
  for(let n=1;n<=35;n++) {
    reach(n===7?"stageSkip":"checkpoint",n);
    const cp=hits("cp"+String(n).padStart(2,"0"));
    assert.equal(cp.length,1);assert.equal(cp[0].deaths,3);
    assert.equal(cp[0].method,n===7?"skip":"play");
  }
  reach("checkpoint",36);assert.equal(hits("cp36").length,0);
  reach("runFinish",36);assert.equal(hits("runFinish").length,1);
  lib.RunAwayTrack("achievementUnlock",0,0,0,0,0,0,"flags15");
  assert.equal(hits("achievementUnlock")[0].achievement,"flags15");
  lib.RunAwayTrack("goldPurchase",250,0,0,0,0,0,"neon");
  assert.equal(hits("goldPurchase")[0].coins,250);
  const tracking=html.slice(html.indexOf("const runCounterId"),html.indexOf("const platform ="));
  const sandbox={local:true,window:{ym:()=>assert.fail("local hit")}};
  vm.runInNewContext(tracking,sandbox);sandbox.window.runAwayTrack("runStart");
  const tags=[];
  const boot={window:{},local:false,URLSearchParams,location:{origin:"https://test.invalid",pathname:"/game/",search:"?private=1"},
    document:{createElement:()=>({}),head:{appendChild:tag=>tags.push(tag)}}};
  vm.runInNewContext(tracking,boot);
  boot.window.runAwayTrack("runStart",0,0,0,0,0,0,"");
  assert.equal(tags.length,1);
  boot.setTimeout=fn=>fn();
  tags[0].onerror();tags[1].onerror();
  assert.equal(tags.length,3);
  assert.equal(boot.window.ym.a.length,2);
  assert.equal(boot.window.ym.a[0][1],"init");
  assert.equal(boot.window.ym.a[0][2].webvisor,false);
  assert.equal(boot.window.ym.a[0][2].url,"https://test.invalid/game/");
  assert.equal(boot.window.ym.a[1][2],"runStart");
  const draft={...boot,window:{ym:(...args)=>goals.push(args)},location:{...boot.location,search:"?draft=true"}};
  vm.runInNewContext(tracking,draft);
  const debug=vm.runInNewContext("metricsPanel={}",draft);
  vm.runInNewContext('trackEvent("adReward",{placement:"shop"})',draft);
  const reward=goals.at(-1);
  assert.equal(reward[2],"adReward");
  assert.equal(reward[3].adReward.environment,"draft");
  assert.equal(reward[3].adReward.placement,"shop");
  assert.match(debug.textContent,/adReward.shop 0\/1/);
  reward[4]();
  assert.match(debug.textContent,/adReward.shop 1\/1/);
  assert.equal(boot.window.ym.a[1][3].runStart.environment,undefined);
  const panel=vm.runInNewContext("metricsPanel={}",boot);
  boot.window.runAwayTrack("shopOpen",0,0,0,0,0,0,"premium");
  assert.match(panel.textContent,/shopOpen 0\/1/);
  boot.window.ym.a[2][4]();
  assert.match(panel.textContent,/shopOpen 1\/1/);
  boot.window.ym=()=>{throw Error("blocked")};
  boot.window.runAwayTrack("runResume",1,1,0,0,0,1,"");
  console.log("PASS 35 checkpoints, skips, finish, shop, ads, purchase, restore, localhost");
  assert(messages.every(m=>m[0]==="WebGameReady"));
  console.log("PASS template startup, jslib, SDK mock, double click, focus/overlay pause and restore");
})().catch(err=>{console.error(err);process.exitCode=1});
