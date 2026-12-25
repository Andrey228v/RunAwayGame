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
const sdk={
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
  assert(messages.every(m=>m[0]==="WebGameReady"));
  console.log("PASS template startup, jslib, SDK mock, double click, focus/overlay pause and restore");
})().catch(err=>{console.error(err);process.exitCode=1});