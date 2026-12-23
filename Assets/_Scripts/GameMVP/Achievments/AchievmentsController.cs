using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces.Game;
using Assets._Scripts.SaveLoad.Service;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Scripts.GameControllers.Achievments
{
    public sealed class AchievementGoal
    {
        public readonly string Id;
        public readonly int Target, Coins, Cups;
        private readonly string[] _titles, _tasks;
        public string Title(int language) => _titles[language];
        public string Task(int language) => _tasks[language];

        public AchievementGoal(string id, int target, int coins, int cups, string titles, string tasks)
        {
            Id = id;
            Target = target;
            Coins = coins;
            Cups = cups;
            _titles = titles.Split('|');
            _tasks = tasks.Split('|');
        }
    }

    public sealed class AchievmentsController : ILoadGame, IDisposable
    {
        public static readonly IReadOnlyList<AchievementGoal> Goals = Array.AsReadOnly(new[]
        {
            new AchievementGoal("ACh_0",1,10,0,"На старт!|Ready, set, go!|Hazır, başla!", "Начни забег|Start a run|Koşuya başla"),
            new AchievementGoal("first_flag",1,10,0,"Первые шаги|First steps|İlk adımlar", "Пройди первый чекпоинт|Reach a checkpoint|İlk kontrol noktasına ulaş"),
            new AchievementGoal("sprint",5,25,0,"Спринтер|Sprinter|Sprinter", "Пройди 5 чекпоинтов за забег|Reach 5 checkpoints in one run|Bir koşuda 5 noktaya ulaş"),
            new AchievementGoal("ACh_3",1,0,1,"Победитель|Winner|Kazanan", "Доберись до финиша|Reach the finish line|Bitişe ulaş"),
            new AchievementGoal("triple",3,50,0,"Хет-трик|Hat trick|Üçleme", "Заверши 3 забега|Finish 3 runs|3 koşu tamamla"),
            new AchievementGoal("champion",10,250,0,"Чемпион|Champion|Şampiyon", "Заверши 10 забегов|Finish 10 runs|10 koşu tamamla"),
            new AchievementGoal("ACh_6",10,5,2,"Копилка|Piggy bank|Kumbara", "Заработай 10 монет|Earn 10 coins|10 altın kazan"),
            new AchievementGoal("style",1,15,0,"Модник|Trendsetter|Moda öncüsü", "Купи первый предмет|Buy your first item|İlk eşyanı satın al"),
            new AchievementGoal("collector",5,100,0,"Коллекционер|Collector|Koleksiyoncu", "Купи 5 разных предметов|Buy 5 different items|5 farklı eşya satın al")
        });

        private readonly AchievmentDictinaryModel _models;
        private readonly WalletController _wallet;
        private readonly GameSaveLoadService _storage;
        public event Action Changed;

        public AchievmentsController(AchievmentDictinaryModel models, WalletController wallet, GameSaveLoadService storage)
        {
            _models = models;
            _wallet = wallet;
            _storage = storage;
        }

        public void Load(GameSaveData profile)
        {
            var entries = profile.AchievmentsData ??= new Dictionary<string, AchievmentData>();
            foreach (var goal in Goals)
            {
                if (!entries.TryGetValue(goal.Id, out var data) || data == null)
                    entries[goal.Id] = data = new AchievmentData();
                data.Id = goal.Id;
                data.TargetValue = goal.Target;
                data.CurrentValue = data.IsUnlock ? goal.Target : Math.Clamp(data.CurrentValue, 0, goal.Target);
                if (!data.IsUnlock)
                    data.IsUnlock = data.IsRevardEnable = data.CurrentValue == goal.Target;
                if (_models.TryGetModel(goal.Id, out var existing))
                    existing.SetData(data);
                else
                {
                    var reward = new AchievmentsReward();
                    if (goal.Coins > 0) reward.AddRevard(new CoinReward(goal.Coins, _wallet));
                    if (goal.Cups > 0) reward.AddRevard(new GobeletReward(goal.Cups, _wallet));
                    _models.TryAddObject(goal.Id, data, reward);
                    Model(goal).OnAchievementDataChanged += Notify;
                }
            }
            RecordPurchases(profile.ShopData?.Owned?.Distinct().Count() ?? 0);
            if (entries["ACh_3"].IsUnlock)
            {
                RecordBest("triple", 1);
                RecordBest("champion", 1);
            }
            Changed?.Invoke();
        }

        private AchievmentModel Model(AchievementGoal goal) =>
            _models.TryGetModel(goal.Id, out var model) ? model : null;

        public AchievmentData Data(int index) => Model(Goals[index]).Data;
        private void Notify(string id, AchievmentData data) => Changed?.Invoke();

        public void RecordPurchases(int count)
        {
            RecordBest("style", count);
            RecordBest("collector", count);
        }

        private void RecordBest(string id, int count)
        {
            if (_models.TryGetModel(id, out var model) && count > model.Data.CurrentValue)
                model.ChangeCurrentProgress(count - model.Data.CurrentValue);
        }

        public bool Claim(int index)
        {
            if (index < 0 || index >= Goals.Count || !Data(index).IsRevardEnable) return false;
            Model(Goals[index]).TakeReward();
            _storage.SaveGame();
            return true;
        }

        public void Dispose()
        {
            foreach (var goal in Goals)
                if (_models.TryGetModel(goal.Id, out var model))
                    model.OnAchievementDataChanged -= Notify;
        }
    }
}