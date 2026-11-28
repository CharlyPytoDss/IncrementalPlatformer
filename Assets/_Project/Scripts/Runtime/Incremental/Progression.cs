using System;
using System.Collections.Generic;
using Game.Core;
using Game.Loop;

namespace Game.Incremental
{
    /// <summary>
    /// Toute la logique "incrémentale", sans dépendance à la scène (testable en EditMode) :
    /// score, niveaux d'upgrades, valeurs calculées, meilleur tour, série, revenu hors ligne.
    ///
    /// Formules (valeur d'un upgrade = Value Per Level × niveau × paliers, voir UpgradeDefinition) :
    ///   ScorePerLap      = (base + Σ ScorePerLap) × (1 + Σ ScoreMultiplier)
    ///   Score d'un tour  = ScorePerLap × (1 + bonus parfait + bonus série + pièces × bonus pièce)
    ///                      + (nouveau record ? RecordBonus × ScorePerLap : 0)
    ///   Tour d'un clone  = ScorePerLap × CloneMultiplier   (champion : ScorePerLap × ChampionMultiplier)
    ///   Prix             = arrondi(prix de base × (1 − réduction))
    /// </summary>
    public class Progression
    {
        readonly List<UpgradeDefinition> _upgrades;
        readonly Dictionary<string, int> _levels = new();

        public double BaseScorePerLap { get; }
        public double BaseCloneMultiplier { get; }

        // Réglages (GameConfig)
        public double StreakStepPerLap { get; set; } = 0.05;
        public double CoinScoreBonus { get; set; } = 0.2;
        public double ChampionCloneMultiplier { get; set; } = 1.0;
        public float OfflineMaxHours { get; set; } = 8f;
        public double MaxPriceDiscount { get; set; } = 0.9;

        public double Score { get; private set; }
        public double TotalScoreEarned { get; private set; }
        public int LapsCompleted { get; private set; }
        /// <summary>Nombre de tours sans mort d'affilée.</summary>
        public int Streak { get; private set; }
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

        public static Progression FromConfig(GameConfig c) =>
            new(c.upgrades, c.baseScorePerLap, c.baseCloneMultiplier)
            {
                StreakStepPerLap = c.streakStepPerLap,
                CoinScoreBonus = c.coinScoreBonus,
                ChampionCloneMultiplier = c.championCloneMultiplier,
                OfflineMaxHours = c.offlineMaxHours,
                MaxPriceDiscount = c.maxPriceDiscount,
            };

        // ---------------------------------------------------------------- Upgrades

        public int GetLevel(UpgradeDefinition def) =>
            def != null && _levels.TryGetValue(def.id, out int lvl) ? lvl : 0;

        public double PriceDiscount => Math.Min(Sum(UpgradeEffect.PriceDiscount), MaxPriceDiscount);
        public double GetCost(UpgradeDefinition def) => Math.Round(def.CostForLevel(GetLevel(def)) * (1 - PriceDiscount));
        public bool IsMaxed(UpgradeDefinition def) => def.IsMaxed(GetLevel(def));
        public bool CanBuy(UpgradeDefinition def) => def != null && !IsMaxed(def) && Score >= GetCost(def);

        /// <summary>
        /// Ce que rapporte le prochain niveau (paliers compris). Pour Score/tour, le gain réel en score par tour
        /// (multiplicateur de score compris). 0 si l'upgrade est au maximum.
        /// </summary>
        public double NextLevelGain(UpgradeDefinition def)
        {
            if (def == null || IsMaxed(def)) return 0;
            int lvl = GetLevel(def);
            double gain = def.ValueAtLevel(lvl + 1) - def.ValueAtLevel(lvl);
            return def.effect == UpgradeEffect.ScorePerLap ? gain * ScoreMultiplier : gain;
        }

        public bool TryBuy(UpgradeDefinition def)
        {
            if (!CanBuy(def)) return false;
            Score -= GetCost(def);
            _levels[def.id] = GetLevel(def) + 1;
            return true;
        }

        /// <summary>Debug : fixe directement le niveau d'un upgrade (gratuit).</summary>
        public void SetLevel(UpgradeDefinition def, int level)
        {
            if (def == null) return;
            if (def.maxLevel > 0) level = Math.Min(level, def.maxLevel);
            if (level <= 0) _levels.Remove(def.id);
            else _levels[def.id] = level;
        }

        public double Sum(UpgradeEffect effect)
        {
            double total = 0;
            foreach (var u in _upgrades)
                if (u.effect == effect)
                    total += u.ValueAtLevel(GetLevel(u));
            return total;
        }

        int SumInt(UpgradeEffect effect) => (int)Math.Round(Sum(effect));
        static float Clamp01(double v) => (float)Math.Max(0, Math.Min(1, v));

        // ---------------------------------------------------------------- Économie

        public double ScoreMultiplier => 1 + Sum(UpgradeEffect.ScoreMultiplier);
        public double ScorePerLap => (BaseScorePerLap + Sum(UpgradeEffect.ScorePerLap)) * ScoreMultiplier;
        public double PerfectLapBonus => Sum(UpgradeEffect.PerfectLapBonus);
        public double RecordBonusFactor => Sum(UpgradeEffect.RecordBonus);
        public double StreakCap => Sum(UpgradeEffect.StreakBonus);
        /// <summary>Bonus de série pour une série de n tours (0.15 = +15 %).</summary>
        public double StreakBonusFor(int streak) => Math.Min(Math.Max(0, streak) * StreakStepPerLap, StreakCap);
        public double CurrentStreakBonus => StreakBonusFor(Streak);
        public double OfflineEfficiency => Sum(UpgradeEffect.OfflineIncome);
        public int CoinCount => SumInt(UpgradeEffect.Coins);
        public float MagnetRange => (float)Sum(UpgradeEffect.MagnetRange);

        // ---------------------------------------------------------------- Clones

        public int CloneCount => SumInt(UpgradeEffect.AddClone);
        public double CloneMultiplier => BaseCloneMultiplier + Sum(UpgradeEffect.CloneMultiplier);
        public double CloneScorePerLap => ScorePerLap * CloneMultiplier;
        public bool HasChampionClone => Sum(UpgradeEffect.ChampionClone) > 0;
        public double ChampionScorePerLap => ScorePerLap * ChampionCloneMultiplier;
        /// <summary>Vitesse de lecture des clones (1 = vitesse du joueur).</summary>
        public float CloneSpeedFactor => 1f + (float)Sum(UpgradeEffect.CloneSpeed);

        bool HasBestLap => BestLap != null && BestLap.Duration > 0.1f;
        /// <summary>Clones normaux actifs : il faut un meilleur tour enregistré pour qu'ils aient un trajet.</summary>
        public int ActiveCloneCount => HasBestLap ? CloneCount : 0;
        public bool ChampionActive => HasBestLap && HasChampionClone;

        public double CloneScorePerSecond
        {
            get
            {
                if (!HasBestLap) return 0;
                double perLap = ActiveCloneCount * CloneScorePerLap + (ChampionActive ? ChampionScorePerLap : 0);
                return perLap * CloneSpeedFactor / BestLap.Duration;
            }
        }

        // ---------------------------------------------------------------- Mouvement / survie

        public bool HasWallJump => Sum(UpgradeEffect.UnlockWallJump) > 0;
        public bool HasDash => Sum(UpgradeEffect.UnlockDash) > 0;
        public float MoveSpeedBonus => (float)Sum(UpgradeEffect.MoveSpeed);
        public int AirJumps => SumInt(UpgradeEffect.AirJump);
        public int ExtraDashes => SumInt(UpgradeEffect.ExtraDash);
        public bool HasDirectionalDash => Sum(UpgradeEffect.DirectionalDash) > 0;
        /// <summary>Multiplicateur de la vitesse de glissade au mur (1 = normal, 0 = accroché).</summary>
        public float WallSlideMultiplier => 1f - Clamp01(Sum(UpgradeEffect.WallGrip));
        public bool HasGlide => Sum(UpgradeEffect.Glide) > 0;
        public float JumpHeightBonus => (float)Sum(UpgradeEffect.JumpHeight);
        public int ShieldsPerLap => SumInt(UpgradeEffect.Shield);
        /// <summary>Multiplicateur du délai de réapparition (1 = normal, 0 = instantané).</summary>
        public float RespawnDelayMultiplier => 1f - Clamp01(Sum(UpgradeEffect.FastRespawn));

        // ---------------------------------------------------------------- Score

        public void AddScore(double amount)
        {
            if (amount <= 0) return;
            Score += amount;
            TotalScoreEarned += amount;
        }

        /// <summary>
        /// Enregistre un tour terminé : calcule le score (avec bonus), met à jour la série et le record.
        /// </summary>
        public void RegisterLap(LapResult result)
        {
            LapsCompleted++;
            Streak = result.Clean ? Streak + 1 : 0;
            result.Streak = Streak;

            bool validRecording = result.Recording != null && result.Recording.IsValid;
            result.NewRecord = result.Clean && validRecording && (BestLapTime < 0f || result.Time < BestLapTime);

            double baseScore = ScorePerLap;
            result.PerfectBonus = result.Clean ? PerfectLapBonus : 0;
            result.StreakBonus = CurrentStreakBonus;
            result.CoinBonus = result.CoinsCollected * CoinScoreBonus;
            result.RecordBonusScore = result.NewRecord ? RecordBonusFactor * baseScore : 0;
            result.ScoreGained = baseScore * (1 + result.PerfectBonus + result.StreakBonus + result.CoinBonus)
                                 + result.RecordBonusScore;
            AddScore(result.ScoreGained);

            if (result.NewRecord)
            {
                BestLapTime = result.Time;
                BestLap = result.Recording;
                BestLapVersion++;
            }
        }

        /// <summary>Remet la série à zéro (appelé à la mort du joueur).</summary>
        public void BreakStreak() => Streak = 0;

        /// <summary>Score gagné hors ligne pour une absence donnée (0 sans l'upgrade ou sans clones).</summary>
        public double ComputeOfflineIncome(double secondsAway)
        {
            if (secondsAway <= 0 || OfflineEfficiency <= 0) return 0;
            double capped = Math.Min(secondsAway, OfflineMaxHours * 3600.0);
            return CloneScorePerSecond * capped * OfflineEfficiency;
        }

        // ---------------------------------------------------------------- Sauvegarde

        public SaveData ToSaveData()
        {
            var data = new SaveData
            {
                score = Score,
                totalScoreEarned = TotalScoreEarned,
                lapsCompleted = LapsCompleted,
                streak = Streak,
                savedAtUtcTicks = DateTime.UtcNow.Ticks,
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
            Streak = data.streak;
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
