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

        private int _isHitID = Shader.PropertyToID("_isHit");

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

            Debug.Log("Trigger");

            if (other.TryGetComponent<PlayerMB>(out _) == false) return;

            OnActivateObject?.Invoke(_id, true, _savePointPlayerPosition.position);
        }

        private void OnDestroy()
        {
            OnActivateObject = null;
        }

        public void UpdateView(bool isActivated)
        {
            if(isActivated == true)
            {
                _isActivated = true;
                Material[] mats = _targetRenderer.materials;
                mats[1] = _activateMaterial;
                _targetRenderer.materials = mats;
            }
            else
            {
                _isActivated = false;
                Material[] mats = _targetRenderer.materials;
                mats[1] = _diactivateMaterail;
                _targetRenderer.materials = mats;
            }
        }
    }
}
