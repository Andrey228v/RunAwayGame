using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces.Game;
using Assets._Scripts.UI._1MenuWindow;
using Assets._Scripts.Utilites.Loger;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;

namespace Assets._Scripts.GameControllers.Wallets
{
    public class WalletController : IInitGame, ISaveGame, ILoadGame, IFinishGame, IResetGame, IDisposable
    {
        private WalletModel _model;
        private readonly List<IWalletView> _views = new(); // сделать тут словарь... вроде как удобнее... или нет??

        private IGameLogger _gameLogger;

        public event Action<int> OnAddCoin;
        public event Action<int> OnAddGobelet;

        public WalletController(IGameLogger gameLogger)
        {
            _gameLogger = gameLogger;
        }

        public void Initialization(GameSaveData gameSaveData)
        {
            var data = gameSaveData.WalletData;

            if(data == null)
            {
                data = new WalletData();
                gameSaveData.WalletData = data;
            }

            _model = new WalletModel(data, _gameLogger);

            _model.OnCoinsChanged += OnCoinsChanged;
            _model.OnGobeletsChanged += GobeletsUpdateView;
        }

        public void Dispose()
        {
            if (_model == null)
            {
                return;
            }

            _model.OnCoinsChanged -= OnCoinsChanged;
            _model.OnGobeletsChanged -= GobeletsUpdateView;
            _views.Clear();
            _model = null;
        }

        public void Save(GameSaveData gameSaveData)
        {
            //Переделать... а что переделывать я забыл...
            gameSaveData.WalletData.Coins = _model.Data.Coins;
            gameSaveData.WalletData.Gobelets = _model.Data.Gobelets;
        }

        public void Load(GameSaveData gameSaveData)
        {
            _model.LoadData(gameSaveData.WalletData);
        }

        public void Finish(GameSaveData gameSaveData)
        {
            AddGobelets(1);
        }

        public void Reset(GameSaveData gameSaveData)
        {
            _model.Reset();
        }

        public void AddView(IWalletView view)
        {
            if (view == null || _views.Contains(view)) return;

            _views.Add(view);
            view.SetCoinsCountText(_model.Data.Coins, 0);
            view.SetGobeletsCountText(_model.Data.Gobelets, 0);
        }

        public void RemoveView(IWalletView view)
        {
            _views.Remove(view);
        }


        private void OnCoinsChanged(int current, int value)
        {
            CoinUpdateView(current, value);
            if (value > 0)
            {
                OnAddCoin?.Invoke(value);
            }
        }

        public void CoinUpdateView(int current, int value)
        {
            foreach(IWalletView view in _views)
            {
                view.SetCoinsCountText(current, value);
            }
        }

        //from model event =>
        public void GobeletsUpdateView(int current, int value)
        {
            foreach (IWalletView view in _views)
            {
                view.SetGobeletsCountText(current, value);
            }
        }

        //from Entery =>
        public bool SpendCoins(int amount) => _model.SpendCoins(amount);

        public bool CanReceiveCoins(int amount) => _model.CanReceiveCoins(amount);

        public void AddConis(int count)
        {
            _model.AddCoins(count);
        }

        //from Entery =>
        public void AddGobelets(int count)
        {
            _model.AddGobelets(count);
            OnAddGobelet?.Invoke(count);
        }
    }
}
