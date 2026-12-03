
using System;
using UnityEngine;

namespace Faro
{
    [Serializable]
    public sealed class FaroCheckpoint
    {
#if FARO_SMOKE
        private const string Slot = "Faro.Checkpoint.Smoke";
#else
        private const string Slot = "Faro.Checkpoint.v1";
#endif
        public const int First = 1;
        public const int Second = 2;
        public const int Third = 3;

        public int checkpoint;
        public int keys;
        public int gates;
        public int coins;
        public int litFires;
        public int spentEmbers;
        public bool bossDefeated;

        public static FaroCheckpoint Read()
        {
            if (!PlayerPrefs.HasKey(Slot))
                return null;

            try
            {
                var state = JsonUtility.FromJson<FaroCheckpoint>(PlayerPrefs.GetString(Slot));
                if (state == null || state.checkpoint is < First or > Third) return null;
                // Saves from the previous build only identify the last fire used.
                if (state.litFires == 0) state.litFires = 1 << (state.checkpoint - 1);
                return state;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public void Save()
        {
            PlayerPrefs.SetString(Slot, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Slot);
            PlayerPrefs.Save();
        }
    }
}
