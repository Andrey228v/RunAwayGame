using System;
using UnityEngine;

namespace Assets.Scripts.SaveLoad
{
    [Serializable]
    public class PlayerData
    {
        public const int MaxBoost = 3;
        public const int SpeedPercent = 3;
        public const int HeightPercent = 4;
        public int FinishBoost;
        public Vector3 PlayerPosition;
        public Quaternion PlayerRotation;

        public PlayerData()
        {
            PlayerPosition = Vector3.zero;
            PlayerRotation = Quaternion.identity;
        }
    }
}
