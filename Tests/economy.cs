using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Assets._Scripts.GameControllers.GameShop;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameControllers.Achievments;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.SaveLoad.Data;
using Assets.Scripts.SaveLoad.Data;

// unity command script eval --file Tests/economy.cs
// Only in-memory data. Never load the current player's save.
void Check(bool ok,string label) { if (!ok) throw new Exception(label); }
var profile = new GameSaveData(new Dictionary<string,LevelData>(), new Dictionary<string,AchievmentData>(),
    new ShopData(), new WalletData(), new SettingsData(), DateTime.UtcNow);
var wallet = new WalletController(null);
wallet.Initialization(profile);
var goals = new AchievmentsController(new AchievmentDictinaryModel(null),wallet,null);
var shop = new ShopController(wallet,null,goals);
var items = ShopController.Items;
Check(items.Count==18 && items.Select(i=>i.Id).Distinct().Count()==18,"catalog");
Check(items.Where(i=>i.Price==0).Select(i=>i.Id).SequenceEqual(new[]{"frost","stream"}),"starter items");
foreach (var group in items.GroupBy(i=>i.Category))
{
    var prices = group.Select(i=>i.Price).ToArray();
    Check(prices.Length==3 && prices[0]<prices[1] && prices[1]<prices[2],"tier order");
    Check(prices[0]<=146,"first run");
}
profile.ShopData.Owned.Add("royal");
profile.ShopData.Character="royal";
shop.Load(profile);
Check(shop.Owns(items[2]) && profile.ShopData.Character=="royal","existing ownership");
var claim = typeof(ShopController).GetMethod("ClaimShopAd",BindingFlags.Instance|BindingFlags.NonPublic);
bool Grant() => (bool)claim.Invoke(shop,null);
Check(Grant() && !Grant() && profile.WalletData.Coins==15,"duplicate");
profile.ShopData=ES3.Deserialize<ShopData>(ES3.Serialize(profile.ShopData));
shop.Load(profile);
Check(!Grant() && profile.WalletData.Coins==15 && !shop.Buy(items[0]),"reload and insufficient funds");
profile.ShopData.NextShopAdUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-1;
Check(Grant() && profile.WalletData.Coins==30,"expiry");
profile.ShopData.NextShopAdUtc=0;
profile.WalletData.Coins=999990;
Check(!Grant() && profile.ShopData.NextShopAdUtc==0,"full wallet");
return "PASS catalog, ownership, wallet, repeat grant, ES3 reload, expiry. Total "+items.Sum(i=>i.Price);

