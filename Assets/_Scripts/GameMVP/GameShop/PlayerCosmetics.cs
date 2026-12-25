using System;
using UnityEngine;

namespace Assets._Scripts.GameControllers.GameShop
{
    // Attach cosmetics only to the local player. The bot uses the same base mesh.
    public sealed class PlayerCosmetics : IDisposable
    {
        private readonly ShopController _shop;
        private float _endPreview;
        internal static readonly string[][] Kits =
        {
            new[] { null, null, "dashArrows", null, "dashBurst", null },
            new[] { "solarKnight", "solarRays", null, "solarEclipse", null, null },
            new[] { "cosmicRift", "riftCrystals", "riftShards", "riftOrbit", "riftWave", "riftPortal" }
        };
        private readonly Transform[] _anchors;
        private readonly SkinnedMeshRenderer _body;
        private readonly Transform[] _skeleton;
        private readonly Mesh _originalMesh;
        private readonly Material[] _originalMaterials;
        private readonly Bounds _originalBounds;
        private readonly GameObject[] _objects = new GameObject[6];
        private readonly string[] _ids = new string[6];

        public PlayerCosmetics(ShopController shop, Transform player)
        {
            _shop = shop;
            _body = player.GetComponentInChildren<SkinnedMeshRenderer>();
            _originalMesh = _body.sharedMesh;
            _originalMaterials = _body.sharedMaterials;
            _originalBounds = _body.localBounds;
            _skeleton = _body.bones;
            _anchors = new[] { Array.Find(_skeleton, b => b.name == "mixamorig:Head"),
                Array.Find(_skeleton, b => b.name == "mixamorig:Spine2"), player, player, player, player };
            _shop.Changed += Refresh;
            _shop.PreviewRequested += Preview;
            Refresh();
        }

        private void Preview(int slot)
        {
            _endPreview = Time.time + 30f;
            Apply(Kits[slot]);
        }

        public void Tick()
        {
            if (_shop.Rental >= 0 && _shop.RentSeconds == 0) _shop.EndRental();
            _shop.TickBonuses();
            if (_endPreview > 0 && Time.time >= _endPreview) Refresh();
        }

        private void Refresh()
        {
            _endPreview = 0;
            Apply(_shop.Rental >= 0 ? Kits[_shop.Rental] : null);
        }

        private void Apply(string[] preview)
        {
            for (int i = 0; i < _objects.Length; i++)
            {
                var id = preview?[i] ?? _shop.Equipped((Category)i);
                if (_ids[i] == id) continue;
                Remove(_objects[i]);
                _ids[i] = id;
                GameObject prefab;
                if ((Category)i == Category.Character)
                {
                    if (string.IsNullOrEmpty(id) || id == "classic")
                    {
                        RestoreBody();
                        continue;
                    }
                    var skin = Resources.Load<PlayerSkin>("RunShop/Skins/" + id);
                    if (!skin || !skin.TryApply(_body, _skeleton))
                    {
                        RestoreBody();
                        Debug.LogWarning($"Missing or incompatible player skin {id}.");
                        continue;
                    }
                    prefab = skin.Headgear;
                    if (!prefab) continue;
                }
                else
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    prefab = Resources.Load<GameObject>("RunShop/" + id);
                }

                if (!prefab || !_anchors[i])
                {
                    Debug.LogWarning($"Cannot attach shop item {id}.");
                    continue;
                }
                _objects[i] = UnityEngine.Object.Instantiate(prefab, _anchors[i], false);
            }
        }

        private void RestoreBody()
        {
            if (!_body) return;
            _body.sharedMesh = _originalMesh;
            _body.bones = _skeleton;
            _body.sharedMaterials = _originalMaterials;
            _body.localBounds = _originalBounds;
        }

        private static void Remove(GameObject instance)
        {
            if (!instance) return;
            instance.SetActive(false);
            UnityEngine.Object.Destroy(instance);
        }

        public void Dispose()
        {
            _shop.Changed -= Refresh;
            _shop.PreviewRequested -= Preview;
            foreach (var instance in _objects)
                Remove(instance);
            RestoreBody();
        }
    }
}