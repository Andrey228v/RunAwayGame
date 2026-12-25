using System;
using System.Collections.Generic;


namespace Assets._Scripts.SaveLoad.Data
{
    [Serializable]
    public class ShopData
    {
        public List<string> Owned = new List<string>();
        public string Character = "classic";
        public string Wings = "";
        public string Trail = "";
        public string Respawn = "";
        public string Jump = "";
        public string Aura = "";

        // Old saves have zero remaining time. Rental does not grant ownership.
        public long NextShopAdUtc;
        public float DoubleGoldLeft;
        public float RentalLeft;
        public int RentalSlot = -1;

    }
}
