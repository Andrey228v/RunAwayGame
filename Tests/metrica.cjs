// node Tests/metrica.cjs [--apply COUNTER_ID]   (Node 18+)
const assert=require("node:assert/strict");
const route=["runStart",...Array.from({length:35},(_,i)=>"cp"+String(i+1).padStart(2,"0")),"runFinish"];
const funnels=Array.from({length:4},(_,i)=>route.slice(9*i,9*i+10));
assert.deepEqual(funnels.flatMap((f,i)=>i?f.slice(1):f),route);
const events=[...route,"runResume","stageDeath","stageSkip","achievementUnlock",
  "shopOpen","shopTab","gallerySelect","itemSelect","goldPurchase","bundleView","bundleTry","bundleRent",
  "adRequest","adOpen","adReward","adClose","adError",
  "purchaseStart","purchaseSuccess","purchaseIncomplete","restoreResult"];
const goals=events.map(url=>({name:url,type:"action",conditions:[{type:"exact",url}]}));
assert.equal(new Set(events).size,goals.length);
funnels.push(["shopOpen","itemSelect","goldPurchase"],["shopOpen","bundleView","purchaseStart","purchaseSuccess"],
  ["adRequest","adOpen","adReward"],["adRequest","adOpen","adClose"]);
async function apply(id,token) {
  assert(/^[1-9]\d+$/.test(id||"") && token,"Expected a counter ID and METRICA_TOKEN");
  const url="https://api-metrika.yandex.net/management/v1/counter/"+id+"/goals";
  const headers={Authorization:"OAuth "+token,"Content-Type":"application/json"};
  async function request(goal) {
    const res=await fetch(url,{headers,redirect:"error",method:goal?"POST":"GET",body:goal?JSON.stringify({goal}):undefined});
    if(!res.ok) throw Error("Metrica "+res.status+" "+(goal?.name||"list"));
    return res.json();
  }
  const {goals:existing}=await request();
  assert(Array.isArray(existing));
  for (const goal of goals) {
    if(existing.some(g=>g.type==="action" && g.conditions?.length===1 && g.conditions[0].type==="exact" && g.conditions[0].url===goal.name)) continue;
    assert(!existing.some(g=>g.name===goal.name),"Conflicting goal "+goal.name);
    await request(goal);
    console.log("Created",goal.name);
    await new Promise(resolve=>setTimeout(resolve,550));
  }
}
if(process.argv[2]==="--apply") apply(process.argv[3],process.env.METRICA_TOKEN).catch(e=>{console.error(e.message);process.exitCode=1});
else console.log(JSON.stringify({goals,funnels},null,2));