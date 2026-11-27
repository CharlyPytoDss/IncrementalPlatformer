using System;
using System.Collections.Generic;
using Game.Core;
using Game.Loop;

namespace Game.Incremental
{
    /// <summary>
    /// Toute la logique "incrémentale", sans dépendance à la scène (testable en EditMode) :
    /// score, niveaux d'upgrades, valeurs calculées, meilleur tour.
    /// </summary>
    public class Progression
    {
        readonly List<UpgradeDefinition> _upgrades;
        readonly Dictionary<string, int> _levels = new();

        public double BaseScorePerLap { get; }
        public double BaseCloneMultiplier { get; }

        public double Score { get; private set; }
        public double TotalScoreEarned { get; private set; }
        public int LapsCompleted { get; private set; }
        public float BestLapTime { get; private set; } = -1f;
        public LapRecording BestLap { get; private set; }
        /// <summary>Incrémenté à chaque nouveau record (les clones s'en servent pour changer de trajet).</summary>
        public int BestLapVersion { get; private set; }

        public IReadOnlyList<UpgradeDefinition> Upgrades => _upgrades;

        public Progression(IEnumerable<UpgradeDefinition> upgrades, double baseScorePerLap = 10, double baseCloneMultiplier = 0.1)
        {
            _upgrades = new List<UpgradeDefinition>();
            if (upgrades != null)
                foreach (var u in upgrades)
                    if (u != null) _upgrades.Add(u);
            BaseScorePerLap = baseScorePerLap;
            BaseCloneMultiplier = baseCloneMultiplier;
        }

        // ---------------------------------------------------------------- Upgrades

        public int GetLevel(UpgradeDefinition def) =>
            def != null && _levels.TryGetValue(def.id, out int lvl) ? lvl : 0;

        public double GetCost(UpgradeDefinition def) => def.CostForLevel(GetLevel(def));
        public bool IsMaxed(UpgradeDefinition def) => def.IsMaxed(GetLevel(def));
        public bool CanBuy(UpgradeDefinition def) => def != null && !IsMaxed(def) && Score >= GetCost(def);

        public bool TryBuy(UpgradeDefinition def)
        {
            if (!CanBuy(def)) return false;
            Score -= GetCost(def);
            _levels[def.id] = GetLevel(def) + 1;
            return true;
        }

        double Sum(UpgradeEffect effect)
        {
            double total = 0;
            foreach (var u in _upgrades)
                if (u.effect == effect)
                    total += u.valuePerLevel * GetLevel(u);
            return total;
        }

        // ---------------------------------------------------------------- Valeurs calculées

        public double ScorePerLap => BaseScorePerLap + Sum(UpgradeEffect.ScorePerLap);
        public int CloneCount => (int)Math.Round(Sum(UpgradeEffect.AddClone));
        public double CloneMultiplier => BaseCloneMultiplier + Sum(UpgradeEffect.CloneMultiplier);
        public double CloneScorePerLap => ScorePerLap * CloneMultiplier;
        public bool HasWallJump => Sum(UpgradeEffect.UnlockWallJump) > 0;
        public bool HasDash => Sum(UpgradeEffect.UnlockDash) > 0;
        public float MoveSpeedBonus => (float)Sum(UpgradeEffect.MoveSpeed);

        /// <summary>Clones actifs : il faut un meilleur tour enregistré pour qu'ils aient un trajet.</summary>
        public int ActiveCloneCount => BestLap != null && BestLap.Duration > 0.1f ? CloneCount : 0;

        public double CloneScorePerSecond =>
            ActiveCloneCount == 0 ? 0 : ActiveCloneCount * CloneScorePerLap / BestLap.Duration;

        // ---------------------------------------------------------------- Score

        public void AddScore(double amount)
        {
            if (amount <= 0) return;
            Score += amount;
            TotalScoreEarned += amount;
        }

        /// <summary>Enregistre un tour terminé : ajoute le score, met à jour le record si le tour est propre.</summary>
        public void RegisterLap(LapResult result)
        {
            result.ScoreGained = ScorePerLap;
            AddScore(result.ScoreGained);
            LapsCompleted++;

            bool validRecording = result.Recording != null && result.Recording.IsValid;
            if (result.Clean && validRecording && (BestLapTime < 0f || result.Time < BestLapTime))
            {
                BestLapTime = result.Time;
                BestLap = result.Recording;
                BestLapVersion++;
                result.NewRecord = true;
            }
        }

        // ---------------------------------------------------------------- Sauvegarde

        public SaveData ToSaveData()
        {
            var data = new SaveData
            {
                score = Score,
                totalScoreEarned = TotalScoreEarned,
                lapsCompleted = LapsCompleted,
                bestLapTime = BestLapTime,
                bestLap = BestLap,
            };
            foreach (var kv in _levels)
                data.upgrades.Add(new UpgradeLevelEntry { id = kv.Key, level = kv.Value });
            return data;
        }

        public void Load(SaveData data)
        {
            _levels.Clear();
            if (data == null) return;

            Score = data.score;
            TotalScoreEarned = data.totalScoreEarned;
            LapsCompleted = data.lapsCompleted;
            BestLap = data.bestLap != null && data.bestLap.IsValid ? data.bestLap : null;
            BestLapTime = BestLap != null ? data.bestLapTime : -1f;
            BestLapVersion++;

            if (data.upgrades == null) return;
            foreach (var e in data.upgrades)
                if (!string.IsNullOrEmpty(e.id) && e.level > 0)
                    _levels[e.id] = e.level;
        }
    }
}
