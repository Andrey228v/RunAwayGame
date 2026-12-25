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
    public enum Category { Character, Wings, Trail, Aura, Jump, Respawn }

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
            new ShopItem("street", Category.Character, 60, "Стритраннер", "Street Runner", "Sokak Koşucusu"),
            new ShopItem("pulse", Category.Character, 150, "Ниндзя тени", "Shadow Ninja", "Gölge Ninja"),
            new ShopItem("royal", Category.Character, 420, "Золотой король", "Golden King", "Altın Kral"),
            new ShopItem("frost", Category.Wings, 0, "Кибер", "Cyber", "Siber"),
            new ShopItem("nova", Category.Wings, 110, "Пустота", "Void", "Boşluk"),
            new ShopItem("blaze", Category.Wings, 360, "Серафим", "Seraph", "Seraf"),
            new ShopItem("stream", Category.Trail, 0, "Молния", "Lightning", "Şimşek"),
            new ShopItem("orbit", Category.Trail, 50, "Глитч", "Glitch", "Glitch"),
            new ShopItem("flare", Category.Trail, 210, "Радуга", "Rainbow", "Gökkuşağı"),
            new ShopItem("inferno", Category.Aura, 130, "Огонь", "Fire", "Ateş"),
            new ShopItem("neon", Category.Aura, 270, "Неон", "Neon", "Neon"),
            new ShopItem("eclipse", Category.Aura, 540, "Тёмная энергия", "Dark Energy", "Karanlık Enerji"),
            new ShopItem("blast", Category.Jump, 100, "Огненный взрыв", "Fire Blast", "Alev Patlaması"),
            new ShopItem("voltage", Category.Jump, 240, "Электрический разряд", "Electric Surge", "Elektrik Deşarjı"),
            new ShopItem("starwave", Category.Jump, 480, "Звёздная волна", "Star Wave", "Yıldız Dalgası"),
            new ShopItem("lifeCubes", Category.Respawn, 140, "Цветные кубики", "Color Cubes", "Renkli Küpler"),
            new ShopItem("lifePortal", Category.Respawn, 320, "Телепортация", "Teleport", "Işınlanma"),
            new ShopItem("lifeGhost", Category.Respawn, 640, "Призрачное исчезновение", "Ghost Fade", "Hayalet")
        });

        private readonly WalletController _wallet;
        private readonly GameSaveLoadService _storage;
        private ShopData _data;
        private readonly AchievmentsController _goals;
        public PremiumStore Premium { get; } = new PremiumStore();
        public event Action Changed;
        public event Action<int> PreviewRequested;

        internal const int ShopAdCoins = 15;
        internal const int FinishAdCoins = 60;
        private const int ShopAdInterval = 90;

        // Only successful shop grants start a wait. Closing the shop or reloading cannot bypass it.
        internal int ShopAdSeconds
        {
            get
            {
                if (_data == null || _data.NextShopAdUtc <= 0) return 0;
                long left = _data.NextShopAdUtc - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                return left > 0 && left <= ShopAdInterval ? (int)left : 0;
            }
        }

        internal bool ClaimShopAd()
        {
            if (_data == null || ShopAdSeconds > 0 || !_wallet.CanReceiveCoins(ShopAdCoins)) return false;
            _data.NextShopAdUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ShopAdInterval;
            _wallet.AddConis(ShopAdCoins);
            return true;
        }

        public int Rental => _storage.Rental;
        public int RentSeconds => _storage.RentSeconds;
        internal void TickBonuses() => _storage.TickBonuses();
        public void Rent(int kit)
        {
            if ((uint)kit >= 3 || Premium.Owns(kit) || RentSeconds > 0) return;
            _storage.SetRental(kit);
            Changed?.Invoke();
        }

        public void EndRental()
        {
            if (Rental < 0) return;
            _storage.SetRental(-1);
            Changed?.Invoke();
        }

        // A fitting never changes ShopData, item ownership or achievements.
        public void PreviewKit(int slot)
        {
            if ((uint)slot < 3) PreviewRequested?.Invoke(slot);
        }

        public ShopController(WalletController wallet, GameSaveLoadService storage, AchievmentsController goals)
        {
            Premium.Updated += purchased =>
            {
                if (_data == null) return;
                if (purchased >= 0 && Premium.Owns(purchased)) Wear(purchased, true);
                else Changed?.Invoke();
            };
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
                string id = Selection(slot);
                if (KitFor(slot, id) < 0 && !HasValidSelection(slot, id))
                    SetSlot(slot, slot == Category.Character ? "classic" : "");
            }
            RecordOutfit();
            Changed?.Invoke();
        }

        private void RecordOutfit() => _goals.RecordOutfit(_data.Character, _data.Wings, _data.Trail);

        private bool HasValidSelection(Category slot, string id)
        {
            foreach (var item in Items)
                if (item.Category == slot && item.Id == id && Owns(item)) return true;
            return false;
        }

        public bool Owns(ShopItem item) => item.Price == 0 || _data.Owned.Contains(item.Id);

        private static int KitFor(Category slot, string id)
        {
            if (!string.IsNullOrEmpty(id))
                for (int i = 0; i < PlayerCosmetics.Kits.Length; i++)
                    if (PlayerCosmetics.Kits[i][(int)slot] == id) return i;
            return -1;
        }

        public string Equipped(Category slot)
        {
            string id = Selection(slot);
            int kit = KitFor(slot, id);
            if (kit < 0 || Premium.Owns(kit)) return id;
            return slot == Category.Character ? "classic" : "";
        }

        public bool Wearing(int kit)
        {
            if (!Premium.Owns(kit)) return false;
            var ids = PlayerCosmetics.Kits[kit];
            for (int i = 0; i < ids.Length; i++)
                if (ids[i] != null && Equipped((Category)i) != ids[i]) return false;
            return true;
        }

        public void Wear(int kit, bool equip)
        {
            if (!Premium.Owns(kit)) return;
            if (equip) EndRental();
            var ids = PlayerCosmetics.Kits[kit];
            for (int i = 0; i < ids.Length; i++)
                if (ids[i] != null && (equip || Selection((Category)i) == ids[i]))
                    SetSlot((Category)i, equip ? ids[i] : i == 0 ? "classic" : "");
            RecordOutfit();
            _storage.SaveGame();
            Changed?.Invoke();
        }

        private string Selection(Category slot) => slot switch
        {
            Category.Character => _data.Character,
            Category.Wings => _data.Wings,
            Category.Trail => _data.Trail,
            Category.Aura => _data.Aura,
            Category.Jump => _data.Jump,
            Category.Respawn => _data.Respawn,
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };

        private void SetSlot(Category slot, string id)
        {
            switch (slot)
            {
                case Category.Character: _data.Character = id; break;
                case Category.Wings: _data.Wings = id; break;
                case Category.Trail: _data.Trail = id; break;
                case Category.Aura: _data.Aura = id; break;
                case Category.Jump: _data.Jump = id; break;
                case Category.Respawn: _data.Respawn = id; break;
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
            string fallback = item.Category == Category.Character ? "classic" : "";
            Apply(item.Category, equipped ? fallback : item.Id);
        }

        private void Apply(Category slot, string id)
        {
            SetSlot(slot, id);
            RecordOutfit();
            _storage.SaveGame();
            Changed?.Invoke();
        }
    }
}