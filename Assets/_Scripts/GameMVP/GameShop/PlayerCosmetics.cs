using System;
using UnityEngine;

namespace Assets._Scripts.GameControllers.GameShop
{
    // Attach cosmetics only to the local player. The bot uses the same base mesh.
    public sealed class PlayerCosmetics : IDisposable
    {
        private readonly ShopController _shop;
        private readonly Transform[] _anchors;
        private readonly GameObject[] _objects = new GameObject[3];
        private readonly string[] _ids = new string[3];

        public PlayerCosmetics(ShopController shop, Transform player)
        {
            _shop = shop;
            var bones = player.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            _anchors = new[] { Array.Find(bones, b => b.name == "mixamorig:Head"),
                Array.Find(bones, b => b.name == "mixamorig:Spine2"), player };
            _shop.Changed += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < _objects.Length; i++)
            {
                var id = _shop.Equipped((Category)i);
                if (_ids[i] == id) continue;
                if (_objects[i]) UnityEngine.Object.Destroy(_objects[i]);
                _ids[i] = id;
                if (string.IsNullOrEmpty(id) || id == "classic") continue;
                var prefab = Resources.Load<GameObject>("RunShop/" + id);
                if (!prefab || !_anchors[i])
                {
                    Debug.LogWarning($"Cannot attach shop item {id}.");
                    continue;
                }
                _objects[i] = UnityEngine.Object.Instantiate(prefab, _anchors[i], false);
            }
        }

        public void Dispose()
        {
            _shop.Changed -= Refresh;
            foreach (var instance in _objects)
                if (instance) UnityEngine.Object.Destroy(instance);
        }
    }
}
