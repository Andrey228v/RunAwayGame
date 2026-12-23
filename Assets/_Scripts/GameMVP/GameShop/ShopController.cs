using Assets._Scripts.GameControllers.Achievments;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces.Game;
using Assets._Scripts.SaveLoad.Service;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;

namespace Assets._Scripts.GameControllers.GameShop
{
    public enum Category { Character, Wings, Trail }

    public sealed class ShopItem
    {
        public readonly string Id;
        public readonly Category Category;
        public readonly int Price;
        private readonly string[] _names;

        public ShopItem(string id, Category category, int price, params string[] names)
        {
            Id = id;
            Category = category;
            Price = price;
            _names = names;
        }

        public string Name(int language) => _names[language];
    }

    public sealed class ShopController : ILoadGame
    {
        public static readonly IReadOnlyList<ShopItem> Items = Array.AsReadOnly(new[]
        {
            new ShopItem("classic", Category.Character, 0, "Бегун", "Runner", "Koşucu"),
            new ShopItem("pulse", Category.Character, 25, "Импульс", "Pulse", "Nabız"),
            new ShopItem("royal", Category.Character, 120, "Король", "King", "Kral"),
            new ShopItem("frost", Category.Wings, 0, "Иней", "Frost", "Kırağı"),
            new ShopItem("nova", Category.Wings, 35, "Сверхновая", "Supernova", "Süpernova"),
            new ShopItem("blaze", Category.Wings, 160, "Феникс", "Phoenix", "Anka"),
            new ShopItem("stream", Category.Trail, 0, "Лазурь", "Azure", "Mavi"),
            new ShopItem("orbit", Category.Trail, 15, "Орбита", "Orbit", "Yörünge"),
            new ShopItem("flare", Category.Trail, 100, "Комета", "Comet", "Kuyruklu Yıldız")
        });

        private readonly WalletController _wallet;
        private readonly GameSaveLoadService _storage;
        private ShopData _data;
        private readonly AchievmentsController _goals;
        public event Action Changed;

        public ShopController(WalletController wallet, GameSaveLoadService storage, AchievmentsController goals)
        {
            _goals = goals;
            _wallet = wallet;
            _storage = storage;
        }

        public void Load(GameSaveData profile)
        {
            _data = profile.ShopData ??= new ShopData();
            _data.Owned ??= new List<string>();
            foreach (Category slot in Enum.GetValues(typeof(Category)))
            {
                string id = Equipped(slot);
                if (!HasValidSelection(slot, id))
                    SetSlot(slot, slot == Category.Character ? "classic" : "");
            }
            Changed?.Invoke();
        }

        private bool HasValidSelection(Category slot, string id)
        {
            foreach (var item in Items)
                if (item.Category == slot && item.Id == id && Owns(item)) return true;
            return false;
        }

        public bool Owns(ShopItem item) => item.Price == 0 || _data.Owned.Contains(item.Id);

        public string Equipped(Category slot) => slot switch
        {
            Category.Character => _data.Character,
            Category.Wings => _data.Wings,
            _ => _data.Trail
        };

        private void SetSlot(Category slot, string id)
        {
            switch (slot)
            {
                case Category.Character: _data.Character = id; break;
                case Category.Wings: _data.Wings = id; break;
                case Category.Trail: _data.Trail = id; break;
            }
        }

        public bool Buy(ShopItem item)
        {
            if (!IsListed(item) || Owns(item) || !_wallet.SpendCoins(item.Price)) return false;
            _data.Owned.Add(item.Id);
            _goals.RecordPurchases(_data.Owned.Count);
            Apply(item.Category, item.Id);
            return true;
        }

        private static bool IsListed(ShopItem item)
        {
            foreach (var entry in Items)
                if (entry == item) return true;
            return false;
        }

        public void Toggle(ShopItem item)
        {
            if (!IsListed(item) || !Owns(item)) return;
            bool equipped = Equipped(item.Category) == item.Id;
            if (equipped && item.Category == Category.Character) return;
            Apply(item.Category, equipped ? "" : item.Id);
        }

        private void Apply(Category slot, string id)
        {
            SetSlot(slot, id);
            _storage.SaveGame();
            Changed?.Invoke();
        }
    }
}
