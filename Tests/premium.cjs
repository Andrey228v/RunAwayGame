// Run from the project root with node Tests/premium.cjs. No network or billing.
const assert=require("node:assert/strict"), fs=require("node:fs");
const html=fs.readFileSync("Assets/WebGLTemplates/RunAway/index.html","utf8");
const source=html.slice(html.indexOf("// Permanent bundles"),html.indexOf("// A placement owns"));
const tests=async()=>{
  let orders=[],calls=0,mode="ok",ready=true,paused=false,replies=[],window={};
  const game={SendMessage:(target,name,data)=>{
    assert.equal(target,"WebGameReady");assert.equal(name,"PremiumResult");replies.push(JSON.parse(data))
  }};
  const products=["neon_dash","solar_knight","cosmic_rift"].map((id,i)=>({id,price:(100+i)+" YAN"}));
  const service={
    getPurchases:async()=>{if(mode==="offline")throw Error();return orders},
    getCatalog:async()=>{if(mode==="catalog")throw Error();return products},
    purchase:async({id})=>{
      calls++;assert(paused);
      if(mode==="cancel")throw Error();
      const p={productID:id,purchaseToken:"test"};
      orders.push(p);if(mode==="disconnect")throw Error();
      return p
    }
  };
  const platform=Promise.resolve({getPayments:async()=>service}),bounded=p=>p;
  const hits=[],trackEvent=(name,p)=>hits.push([name,p]);
  const api=eval(source+"\nfunction updatePause(){paused=paymentActive} ;({buyKit,refreshKits})");
  const last=()=>replies.at(-1);
  await api.refreshKits();assert.equal(last().owned,0);assert.equal(last().prices[2],"102 YAN");
  mode="cancel";await api.buyKit(1);assert.equal(last().status,"cancel");assert.equal(last().owned,0);assert(!paused);
  mode="ok";await Promise.all([api.buyKit(1),api.buyKit(1)]);assert.equal(calls,2);assert.equal(last().owned,2);
  await api.buyKit(1);assert.equal(calls,2);
  mode="disconnect";await api.buyKit(2);assert.equal(last().owned,6);assert.equal(last().purchased,2);assert(!paused);
  mode="ok";await api.buyKit(0);assert.equal(last().owned,7);
  orders.push(...orders,{productID:"other"});await api.refreshKits();assert.equal(last().owned,7);
  mode="offline";await api.refreshKits();assert.equal(last().status,"error");assert.equal(last().owned,7);
  mode="catalog";orders=[orders[0]];await api.refreshKits();assert.equal(last().owned,2);assert(!last().prices[0]);
  mode="ok";orders=[];await api.refreshKits();assert.equal(last().owned,0);
  assert(!JSON.stringify(replies).includes("purchaseToken"));
  assert.deepEqual(hits.filter(([n])=>n==="purchaseSuccess").map(([,p])=>p.item),["solar_knight","cosmic_rift","neon_dash"]);
  assert.equal(hits.filter(([n])=>n==="purchaseIncomplete").length,1);
  assert(!JSON.stringify(hits).includes("purchaseToken"));
  console.log("PASS catalog, cancellation, duplicate, interrupted purchase, all kits, restore, offline, missing catalog, empty account");
};
tests().catch(e=>{console.error(e);process.exitCode=1});