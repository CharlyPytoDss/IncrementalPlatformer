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
        public int version = 2;
        public double score;
        public double totalScoreEarned;
        public int lapsCompleted;
        public int streak;
        /// <summary>Date de la sauvegarde (DateTime.UtcNow.Ticks), pour le revenu hors ligne.</summary>
        public long savedAtUtcTicks;
        public List<UpgradeLevelEntry> upgrades = new();
        public float bestLapTime = -1f;
        public LapRecording bestLap;
    }
}
