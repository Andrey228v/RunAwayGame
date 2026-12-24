using System;
using System.Runtime.InteropServices;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.UI._1MenuWindow;
using Assets.Scripts.SaveLoad.Data;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.GameMVP
{
    public sealed class StartRecords : IStartable, IDisposable, IWalletView
    {
        private readonly LanguageModel _language;
        private readonly LevelData _level;
        private readonly WalletController _wallet;
        private readonly LevelLoopService _loop;
        private RecordDisplay _display;
        private int _cups;

        public StartRecords(LanguageModel language, LevelData level, WalletController wallet, LevelLoopService loop)
        {
            _language = language;
            _level = level;
            _wallet = wallet;
            _loop = loop;
        }

        public void Start()
        {
            _display = new GameObject("StartRecords").AddComponent<RecordDisplay>();
            _display.Build();
            _language.OnLanguageChanged += Localize;
            _loop.LevelFinished += Publish;
            _wallet.AddView(this);
        }

        private void Localize(LanguageType _) => _display.Refresh(_language.CurrentLanguage, _cups, _level.BestRunMs);

        public void SetCoinsCountText(int actual, int delta) { }
        public void SetGobeletsCountText(int actual, int delta)
        {
            _cups = actual;
            Publish();
        }

        private void Publish()
        {
            Localize(_language.CurrentLanguage);
#if UNITY_WEBGL && !UNITY_EDITOR
            RunAwayRecords(_cups, _level.BestRunMs);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void RunAwayRecords(int cups, int bestMs);
#endif

        public void Dispose()
        {
            _loop.LevelFinished -= Publish;
            _wallet.RemoveView(this);
            _language.OnLanguageChanged -= Localize;
            if (_display) UnityEngine.Object.Destroy(_display.gameObject);
        }
    }
}
