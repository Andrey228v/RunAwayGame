using System;
using System.Runtime.InteropServices;
using Assets.Scripts.SaveLoad.Data;

namespace Assets._Scripts.SaveLoad.Service
{
    internal static class CloudProfile
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] internal static extern string RunAwayAccount();
        [DllImport("__Internal")] internal static extern string RunAwayLoad();
        [DllImport("__Internal")] internal static extern int RunAwayPreferCloud();
        [DllImport("__Internal")] internal static extern void RunAwaySave(string value);
#endif
        internal static GameSaveData Choose(GameSaveData local, string remote)
        {
            if (string.IsNullOrEmpty(remote)) return local;
            var incoming = ES3.Deserialize<GameSaveData>(Convert.FromBase64String(remote));
            if (incoming?.SettingsData == null || incoming.WalletData == null ||
                incoming.LevelsData == null || incoming.LastSaveTime == default)
                throw new FormatException("Incomplete profile");
            return local == null || incoming.LastSaveTime > local.LastSaveTime ? incoming : local;
        }
    }
}
