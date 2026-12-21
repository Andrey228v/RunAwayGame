using Assets._Scripts.ObjectsScripts.Player;
using System;
using UnityEngine;
    
namespace Assets._Scripts.ObjectsScripts.Points.CheckPoint
{
    public class CheckPointView : MonoBehaviour
    {
        [SerializeField] private string _id;
        [SerializeField] private Renderer _targetRenderer;
        [SerializeField] private Material _targetMaterial;
        [SerializeField] private Material _activateMaterial;
        [SerializeField] private Material _diactivateMaterail;
        [SerializeField] private Transform _savePointPlayerPosition;

        public event Action<string, bool, Vector3> OnActivateObject;

        public string Id => _id;

        private bool _isActivated = false;

        private void Start()
        {
            if (_targetRenderer == null) _targetRenderer = GetComponent<Renderer>();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_id == null)
            {
                Debug.LogError($"{_id}: _id is not set!", this);
            }

            if (_savePointPlayerPosition == null)
            {
                Debug.LogError($"{_savePointPlayerPosition}: _savePointPlayerPosition is not set!", this);
            }
        }
#endif

        private void OnTriggerEnter(Collider other)
        {
            if (_isActivated) return;

            if (other.TryGetComponent<PlayerMB>(out _) == false) return;

            var spawn = _savePointPlayerPosition.position;
            if (_savePointPlayerPosition == transform) spawn += Vector3.up;
            OnActivateObject?.Invoke(_id, true, spawn);
        }

        private void OnDestroy()
        {
            OnActivateObject = null;
        }

        public void UpdateView(bool isActivated)
        {
            _isActivated = isActivated;
            var materials = _targetRenderer.sharedMaterials;
            if (materials.Length == 0) return;
            int index = materials.Length > 1 ? 1 : 0;
            materials[index] = isActivated ? _activateMaterial : _diactivateMaterail;
            _targetRenderer.sharedMaterials = materials;
        }
    }
}
