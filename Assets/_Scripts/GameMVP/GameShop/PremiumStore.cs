using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Assets._Scripts.GameControllers.GameShop
{
    // Only the SDK can populate this session's entitlements. Saves store outfit choices only.
    public sealed class PremiumStore
    {
        [Serializable]
        private class Reply
        {
            public string status = "";
            public string[] prices = null;
            public bool sales = false;
            public int owned = 0;
            public int purchased = -1;
        }

        private static PremiumStore _active;
        private int _owned;
        private string[] _prices;
        public event Action<int> Updated;
        public string Status { get; private set; } = "offline";
        public bool SalesEnabled { get; private set; }
        public bool Busy => Status == "waiting";
        public bool Owns(int slot) => (uint)slot < 3 && (_owned & (1 << slot)) != 0;
        public string Price(int slot) => (uint)slot < 3 && _prices?.Length == 3 ? _prices[slot] : null;

        public void Bind()
        {
            _active = this;
#if UNITY_WEBGL && !UNITY_EDITOR
            Status = "waiting";
#endif
        }

        public void Unbind()
        {
            if (_active == this) _active = null;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void RunAwayPremium(int slot);
#endif
        public void Request(int slot)
        {
            if (Busy || slot < -1 || slot > 2 || (slot >= 0 && (!SalesEnabled || Owns(slot) || string.IsNullOrEmpty(Price(slot))))) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            Status = "waiting";
            RunAwayPremium(slot);
#else
            Status = "offline";
#endif
            Updated?.Invoke(-1);
        }

        internal static void Receive(string json)
        {
            if (_active == null) return;
            var reply = JsonUtility.FromJson<Reply>(json);
            if (reply == null) return;
            var store = _active;
            int added = reply.owned & ~store._owned;
            store._owned = reply.owned & 7;
            store._prices = reply.prices;
            store.SalesEnabled = reply.sales;
            store.Status = reply.status;
            int i = reply.purchased;
            store.Updated?.Invoke(reply.status == "bought" && store.Owns(i) && (added & (1 << i)) != 0 ? i : -1);
        }
    }
}