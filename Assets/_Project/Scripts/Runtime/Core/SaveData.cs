using System;
using System.Collections.Generic;
using Game.Loop;

namespace Game.Core
{
    [Serializable]
    public class UpgradeLevelEntry
    {
        public string id;
        public int level;
    }

    /// <summary>Contenu du fichier de sauvegarde (JSON).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public double score;
        public double totalScoreEarned;
        public int lapsCompleted;
        public List<UpgradeLevelEntry> upgrades = new();
        public float bestLapTime = -1f;
        public LapRecording bestLap;
    }
}
