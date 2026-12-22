using System;
using UnityEngine;

namespace Assets._Scripts.UI
{
    public class UnitInfoUIView : MonoBehaviour
    {

        public event Action OnDestroyView;

        private void OnDestroy()
        {
            OnDestroyView?.Invoke();
        }

        public void RotateToCamera(Vector3 direction)
        {
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = targetRotation;
            }
        }
    }
}
