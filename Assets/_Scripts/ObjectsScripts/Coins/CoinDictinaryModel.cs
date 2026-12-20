using Assets._Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;

namespace Assets._Scripts.ObjectsScripts.Coins
{
    public class CoinDictinaryModel : IDisposable
    {
        private readonly Dictionary<string, CoinModel> _objectModels;

        public Dictionary<string, CoinModel> ObjectModelds => _objectModels; //хотелось бы это убрать, чтобы сссылки не было лишней.

        public CoinDictinaryModel()
        {
            _objectModels = new Dictionary<string, CoinModel>();
        }

        public void Dispose()
        {
            _objectModels.Clear();
        }

        public CoinModel AddObject(CoinData data)
        {
            CoinModel model = new CoinModel(data);

            if(_objectModels.TryAdd(data.Id, model) == false)
                throw new ArgumentNullException("ERROR KEY");

            return model;
        }

        public bool TryGetModel(string id, out CoinModel model)
        {
            bool isFind = false;
            model = null;

            if (_objectModels.TryGetValue(id, out CoinModel value))
            {
                model = value;
                isFind = true;
            }

            return isFind;
        }
    }
}
