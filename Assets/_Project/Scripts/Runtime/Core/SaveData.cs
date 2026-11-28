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

    /// <summary>Record d'une boucle (niveau 2 et suivants ; le niveau 1 est aussi dans bestLap/bestLapTime).</summary>
    [Serializable]
    public class LoopRecordEntry
    {
        public int loop;
        /// <summary>Record du niveau 1 (boucle 0), gardé à part pour relire les anciennes sauvegardes.</summary>
        public float bestLapTime = -1f;
        public LapRecording bestLap;
        /// <summary>Records des autres boucles.</summary>
        public List<LoopRecordEntry> loopRecords = new();
    }

    /// <summary>Contenu du fichier de sauvegarde (JSON).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 3;
        public double score;
        public double totalScoreEarned;
        public int lapsCompleted;
        public int streak;
        /// <summary>Date de la sauvegarde (DateTime.UtcNow.Ticks), pour le revenu hors ligne.</summary>
        public long savedAtUtcTicks;
        public List<UpgradeLevelEntry> upgrades = new();
        /// <summary>Record du niveau 1 (boucle 0), gardé à part pour relire les anciennes sauvegardes.</summary>
        public float bestLapTime = -1f;
        public LapRecording bestLap;
        /// <summary>Records des autres boucles.</summary>
        public List<LoopRecordEntry> loopRecords = new();
    }
}
