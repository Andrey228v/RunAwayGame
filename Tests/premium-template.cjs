// Exercise the actual Unity WebGL template and .jslib bridge without opening the SDK or spending currency.
const vm = require("node:vm");
const fs = require("node:fs");
const assert = require("node:assert/strict");
const html = fs.readFileSync("Assets/WebGLTemplates/RunAway/index.html","utf8");
const bridge = fs.readFileSync("Assets/Plugins/WebGL/RunAway.jslib","utf8");
const events={}, callbacks={}, messages=[], orders=[], lib={};
const listen=(type,fn)=>{(events[type]??=[]).push(fn)};
const emit=type=>events[type].forEach(fn=>fn());
let finish, count=0;
let clock=0, full, rewarded;
const goals=[];
const sdk={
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
const page={
  performance:{now:()=>clock},UTF8ToString:value=>value,ym:(...args)=>goals.push(args),
  console,location:{hostname:"test.invalid"},navigator:{language:"ru"},
  queueMicrotask,setTimeout:(fn,ms)=>setTimeout(fn,ms).unref(),clearTimeout,
  addEventListener:listen,dispatchEvent:event=>emit(event.type),Event,
  YaGames:{init:async()=>sdk}, LibraryManager:{library:lib},mergeInto:Object.assign,
  document:{querySelector:()=>({remove(){},focus(){}}),documentElement:{},hasFocus:()=>true,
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
  clock+=190000;lib.RunAwayShowVideo();await tick();
  rewarded.onOpen();rewarded.onRewarded();rewarded.onClose();
  assert.equal(lib.RunAwayReplay(),0);
  clock+=180001;assert.equal(lib.RunAwayReplay(),1);await tick();
  full.onOpen();full.onClose(true);assert.equal(replays(),2);
  const reach=()=>lib.RunAwayTrack("checkpoint",1,2,3,45200,0,0,"");
  reach();assert.equal(goals.length,0);
  const tracking=html.slice(html.indexOf("const runCounterId"),html.indexOf("const platform ="));
  vm.runInContext("{"+tracking.replace("runCounterId = 0","runCounterId = 123")+"}",page);
  reach();assert.equal(goals[0][2],"checkpoint");assert.equal(goals[0][3].deaths,3);
  lib.RunAwayTrack("achievementUnlock",0,0,0,0,0,0,"flags15");
  assert.equal(goals[1][3].achievement,"flags15");
  console.log("PASS interstitial frequency, overlap, close/error, rewarded cooldown and offline/active goals");
  assert(messages.every(m=>m[0]==="WebGameReady"));
  console.log("PASS template startup, jslib, SDK mock, double click, focus/overlay pause and restore");
})().catch(err=>{console.error(err);process.exitCode=1});