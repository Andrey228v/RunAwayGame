using System;
using UnityEngine;

namespace Assets._Scripts.GameControllers.GameShop
{
    // Export in Unit's bind pose and renderer space. Only the visual data is retained.
    public sealed class PlayerSkin : ScriptableObject
    {
        [SerializeField] private Mesh _mesh;
        [SerializeField] private Material[] _materials;
        [SerializeField] private string[] _bones;
        [SerializeField] private string _root;
        [SerializeField] private Bounds _bounds;
        [SerializeField] private GameObject _headgear;

        public GameObject Headgear => _headgear;

        public bool TryApply(SkinnedMeshRenderer body, Transform[] skeleton)
        {
            // Static showroom renderers share these meshes. Refuse a stripped mesh instead of drawing a floating bind pose.
            if (!_mesh || !_mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight) ||
                !_mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendIndices) ||
                !body.rootBone || body.rootBone.name != _root ||
                _bones == null || _bones.Length == 0 || _bones.Length != _mesh.bindposeCount ||
                _materials == null || _materials.Length != _mesh.subMeshCount ||
                Array.Exists(_materials, m => !m)) return false;

            var mapped = new Transform[_bones.Length];
            for (int i = 0; i < mapped.Length; i++)
            {
                string key = _bones[i];
                mapped[i] = Array.Find(skeleton, t => t && t.name == key);
                if (!mapped[i] || Array.IndexOf(mapped, mapped[i], 0, i) >= 0) return false;
            }

            body.sharedMesh = _mesh;
            body.bones = mapped;
            body.sharedMaterials = _materials;
            body.localBounds = _bounds;
            return true;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CONTEXT/SkinnedMeshRenderer/Create RunAway Skin")]
        private static void Export(UnityEditor.MenuCommand command)
        {
            var source = (SkinnedMeshRenderer)command.context;
            if (!source.rootBone || !source.sharedMesh || Array.Exists(source.bones, t => !t))
            {
                Debug.LogError("Select a bound skinned mesh with a root bone.", source);
                return;
            }

            string path = UnityEditor.EditorUtility.SaveFilePanelInProject("Create RunAway Skin",
                source.name, "asset", "Use the shop item ID", "Assets/Resources/RunShop/Skins");
            if (string.IsNullOrEmpty(path)) return;
            var skin = CreateInstance<PlayerSkin>();
            skin.Configure(source, source.sharedMesh, source.sharedMaterials, null);
            UnityEditor.AssetDatabase.CreateAsset(skin, path);
            UnityEditor.Selection.activeObject = skin;
        }

        public void Configure(SkinnedMeshRenderer source, Mesh mesh, Material[] materials, GameObject headgear)
        {
            _mesh = mesh;
            _materials = materials;
            _bones = Array.ConvertAll(source.bones, t => t.name);
            _root = source.rootBone.name;
            _bounds = source.localBounds;
            _headgear = headgear;
        }
#endif
    }
}