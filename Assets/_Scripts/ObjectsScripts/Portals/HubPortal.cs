using Assets._Scripts.ObjectsScripts.Player;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Portals
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HubPortal : MonoBehaviour
    {
        [SerializeField] private LevelConfig _destination;
        [SerializeField] private bool _courseEntrance;
        public event System.Action<PlayerMB, LevelConfig> Entered;

        private void OnTriggerEnter(Collider other)
        {
            if (!_courseEntrance && !_destination) return;
            if (other.GetComponentInParent<PlayerMB>() is PlayerMB player)
                Entered?.Invoke(player, _courseEntrance ? null : _destination);
        }
    }
}
