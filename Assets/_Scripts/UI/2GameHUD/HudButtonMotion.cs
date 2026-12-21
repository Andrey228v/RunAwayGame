using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Scripts.UI
{
    public sealed class HudButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        private bool _hover;
        public void OnPointerEnter(PointerEventData e) { _hover = true; Scale(1.08f); }
        public void OnPointerExit(PointerEventData e) { _hover = false; Scale(1f); }
        public void OnPointerDown(PointerEventData e) => Scale(.92f);
        public void OnPointerUp(PointerEventData e) => Scale(_hover ? 1.08f : 1f);
        private void OnDisable() { _hover = false; Scale(1f); }
        private void Scale(float value) => transform.localScale = Vector3.one * value;
    }
}
