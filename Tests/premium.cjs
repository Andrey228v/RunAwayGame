// Run from the project root with node Tests/premium.cjs. No network or billing.
const assert=require("node:assert/strict"), fs=require("node:fs");
const html=fs.readFileSync(process.argv[2]||"Assets/WebGLTemplates/RunAway/index.html","utf8");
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
  const elements=[];
  const document={body:{appendChild:img=>elements.push(img)},createElement:()=>({
    style:{},remove(){this.removed=true},removeAttribute(){delete this.src}
  })};
  const closed=eval(source.replace("const salesEnabled = true;","const salesEnabled = false;")+"\n;({buyKit,refreshKits})");
  products[0].getPriceCurrencyImage=size=>"https://example.invalid/"+size+".png";
  products[1].getPriceCurrencyImage=()=>{throw Error("unavailable")};
  await closed.refreshKits();assert.equal(replies.at(-1).sales,false);
  await closed.buyKit(0);assert.equal(calls,0);
  orders=[{productID:"solar_knight"}];await closed.refreshKits(true);
  assert.equal(replies.at(-1).owned,2);
  window.runAwayCurrency(0,0,.25,.5,.1,.2);
  const icon=elements[0];
  assert.equal(icon.src,"https://example.invalid/medium.png");
  assert.equal(icon.style.left,"25%");assert.equal(icon.style.height,"20%");
  icon.onerror();assert.equal(icon.src,"https://example.invalid/small.png");
  icon.onload();assert.equal(icon.hidden,false);
  products[0].getPriceCurrencyImage=()=>"data:image/svg+xml,test";
  products[0].price="15 TST";
  await closed.refreshKits();assert.equal(icon.src,"data:image/svg+xml,test");
  assert.equal(replies.at(-1).prices[0],"15 TST");
  window.runAwayCurrency(0,1,.1,.1,.2,.3);assert.equal(icon.hidden,true);
  window.runAwayCurrency(0,-1);assert.equal(icon.removed,true);
  orders=[];
  const api=eval(source.replace("const salesEnabled = false;","const salesEnabled = true;")+"\nfunction updatePause(){paused=paymentActive} ;({buyKit,refreshKits})");
  const last=()=>replies.at(-1);
  await api.refreshKits();assert.equal(last().sales,true);assert.equal(last().owned,0);assert.equal(last().prices[2],"102 YAN");
  mode="cancel";await api.buyKit(1);assert.equal(last().status,"cancel");assert.equal(last().owned,0);assert(!paused);
  mode="ok";await Promise.all([api.buyKit(1),api.buyKit(1)]);assert.equal(calls,2);assert.equal(last().owned,2);
  await api.buyKit(1);assert.equal(calls,2);
  mode="disconnect";await api.buyKit(2);assert.equal(last().owned,6);assert.equal(last().purchased,2);assert(!paused);
  mode="ok";await api.buyKit(0);assert.equal(last().owned,7);
  orders.push(...orders,{productID:"other"});await api.refreshKits();assert.equal(last().owned,7);
  mode="offline";await api.refreshKits();assert.equal(last().status,"error");assert.equal(last().owned,7);
  mode="catalog";orders=[orders[0]];await api.refreshKits();assert.equal(last().owned,2);assert(!last().prices[0]);
  mode="ok";orders=[];await api.refreshKits();assert.equal(last().owned,0);
  const original=service.getCatalog;
  service.getCatalog=()=>{throw Error("catalog unavailable")};
  orders=[{productID:"cosmic_rift"}];await api.refreshKits(true);
  assert.equal(last().owned,4);assert(!last().prices[1]);
  service.getCatalog=async()=>[{id:"solar_knight",priceValue:"30",priceCurrencyCode:"TST"}];
  await api.refreshKits();assert.deepEqual(last().prices,["","30 TST",""]);
  service.getCatalog=original;
  console.log("PASS sales gate, restore while closed, icon fallback, TST, removal, partial catalog");
  assert(!JSON.stringify(replies).includes("purchaseToken"));
  assert.deepEqual(hits.filter(([n])=>n==="purchaseSuccess").map(([,p])=>p.item),["solar_knight","cosmic_rift","neon_dash"]);
  assert.equal(hits.filter(([n])=>n==="purchaseIncomplete").length,1);
  assert(!JSON.stringify(hits).includes("purchaseToken"));
  console.log("PASS catalog, cancellation, duplicate, interrupted purchase, all kits, restore, offline, missing catalog, empty account");
};
tests().catch(e=>{console.error(e);process.exitCode=1});