using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Portals
{
    public sealed class HubLayout
    {
        public Transform Spawn { get; }
        public HubPortal[] Entrances { get; }
        public HubLayout(Transform spawn, HubPortal[] entrances)
        {
            Spawn = spawn;
            Entrances = entrances;
        }
    }
}
