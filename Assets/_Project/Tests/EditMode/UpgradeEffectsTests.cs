using System.Collections.Generic;
using Game.Core;
using Game.Incremental;
using Game.Loop;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Tests des formules de chaque type d'upgrade (voir l'en-tête de Progression).</summary>
    public class UpgradeEffectsTests
    {
        readonly List<Object> _created = new();

        UpgradeDefinition Def(UpgradeEffect effect, float value, int max = 0, double cost = 0)
        {
            var d = ScriptableObject.CreateInstance<UpgradeDefinition>();
            d.id = effect.ToString();
            d.effect = effect;
            d.valuePerLevel = value;
            d.baseCost = cost;
            d.costGrowth = 1;
            d.maxLevel = max;
            _created.Add(d);
            return d;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        static LapRecording Recording(float duration)
        {
            var r = new LapRecording(0.02f);
            int n = Mathf.RoundToInt(duration / 0.02f) + 1;
            for (int i = 0; i < n; i++) r.AddSample(new Vector2(i, 0), false, 0);
            return r;
        }

        static Progression With(params (UpgradeDefinition def, int level)[] levels)
        {
            var defs = new List<UpgradeDefinition>();
            foreach (var (def, _) in levels) defs.Add(def);
            var p = new Progression(defs, baseScorePerLap: 10, baseCloneMultiplier: 0.1);
            foreach (var (def, level) in levels) p.SetLevel(def, level);
            return p;
        }

        [Test]
        public void ScoreMultiplier_MultipliesFlatScore()
        {
            var flat = Def(UpgradeEffect.ScorePerLap, 5);
            var mult = Def(UpgradeEffect.ScoreMultiplier, 0.1f);
            var p = With((flat, 1), (mult, 2));
            Assert.AreEqual(18, p.ScorePerLap, 1e-9); // (10 + 5) × 1.2
        }

        [Test]
        public void PerfectLap_OnlyForCleanLaps()
        {
            var p = With((Def(UpgradeEffect.PerfectLapBonus, 0.1f, 5), 3));
            var clean = new LapResult(10, true, Recording(10));
            p.RegisterLap(clean);
            Assert.AreEqual(13, clean.ScoreGained, 1e-9);

            var dirty = new LapResult(10, false, Recording(10));
            p.RegisterLap(dirty);
            Assert.AreEqual(10, dirty.ScoreGained, 1e-9);
        }

        [Test]
        public void Streak_GrowsPerCleanLap_IsCapped_AndResetsOnDeath()
        {
            var p = With((Def(UpgradeEffect.StreakBonus, 0.1f, 5), 1)); // plafond +10 %, pas de +5 %
            var lap1 = new LapResult(30, true, Recording(30)); p.RegisterLap(lap1);
            var lap2 = new LapResult(30, true, Recording(30)); p.RegisterLap(lap2);
            var lap3 = new LapResult(30, true, Recording(30)); p.RegisterLap(lap3);
            Assert.AreEqual(0.05, lap1.StreakBonus, 1e-9);
            Assert.AreEqual(0.10, lap2.StreakBonus, 1e-9);
            Assert.AreEqual(0.10, lap3.StreakBonus, 1e-9, "plafonné");
            Assert.AreEqual(3, p.Streak);

            p.BreakStreak();
            Assert.AreEqual(0, p.Streak);
            var dirty = new LapResult(30, false, Recording(30)); p.RegisterLap(dirty);
            Assert.AreEqual(0, dirty.StreakBonus, 1e-9);
        }

        [Test]
        public void RecordBonus_OnlyWhenBeatingRecord()
        {
            var p = With((Def(UpgradeEffect.RecordBonus, 1, 5), 2));
            var first = new LapResult(20, true, Recording(20)); p.RegisterLap(first);
            Assert.IsTrue(first.NewRecord);
            Assert.AreEqual(20, first.RecordBonusScore, 1e-9);
            Assert.AreEqual(30, first.ScoreGained, 1e-9);

            var slower = new LapResult(25, true, Recording(25)); p.RegisterLap(slower);
            Assert.AreEqual(0, slower.RecordBonusScore, 1e-9);
        }

        [Test]
        public void Coins_AddPercentPerCoin()
        {
            var p = With((Def(UpgradeEffect.Coins, 1, 5), 3));
            p.CoinScoreBonus = 0.2;
            Assert.AreEqual(3, p.CoinCount);
            var lap = new LapResult(10, false, Recording(10), coinsCollected: 2);
            p.RegisterLap(lap);
            Assert.AreEqual(14, lap.ScoreGained, 1e-9);
        }

        [Test]
        public void PriceDiscount_ReducesCosts_AndIsCapped()
        {
            var discount = Def(UpgradeEffect.PriceDiscount, 0.05f, 0);
            var item = Def(UpgradeEffect.ScorePerLap, 1, 0, cost: 100);
            var p = With((discount, 2), (item, 0));
            Assert.AreEqual(90, p.GetCost(item), 1e-9);

            p.MaxPriceDiscount = 0.5;
            p.SetLevel(discount, 50); // 250 % demandé
            Assert.AreEqual(50, p.GetCost(item), 1e-9);
        }

        [Test]
        public void Clones_SpeedAndChampion_RaiseIncomePerSecond()
        {
            var clone = Def(UpgradeEffect.AddClone, 1);
            var speed = Def(UpgradeEffect.CloneSpeed, 0.1f, 5);
            var champ = Def(UpgradeEffect.ChampionClone, 1, 1);
            var p = With((clone, 2), (speed, 5), (champ, 1));
            p.RegisterLap(new LapResult(10, true, Recording(10)));

            Assert.AreEqual(1.5f, p.CloneSpeedFactor, 1e-6);
            Assert.IsTrue(p.ChampionActive);
            // (2 × 10 × 0.1 + 10 × 1.0) × 1.5 / 10 s = 1.8 /s
            Assert.AreEqual(1.8, p.CloneScorePerSecond, 1e-3);
        }

        [Test]
        public void OfflineIncome_UsesEfficiency_AndMaxHours()
        {
            var clone = Def(UpgradeEffect.AddClone, 1);
            var offline = Def(UpgradeEffect.OfflineIncome, 0.1f, 5);
            var p = With((clone, 1), (offline, 0));
            p.RegisterLap(new LapResult(10, true, Recording(10)));
            Assert.AreEqual(0, p.ComputeOfflineIncome(3600), 1e-9, "sans l'upgrade");

            p.SetLevel(offline, 2);       // 20 %
            p.OfflineMaxHours = 1f;
            // 0.1 /s × 3600 s (plafond 1 h) × 0.2
            Assert.AreEqual(72, p.ComputeOfflineIncome(10 * 3600), 1e-3);
        }

        [Test]
        public void MovementAndSurvivalValues()
        {
            var grip = Def(UpgradeEffect.WallGrip, 0.5f, 2);
            var respawn = Def(UpgradeEffect.FastRespawn, 0.5f, 2);
            var air = Def(UpgradeEffect.AirJump, 1, 2);
            var dash = Def(UpgradeEffect.ExtraDash, 1, 2);
            var shield = Def(UpgradeEffect.Shield, 1, 5);
            var p = With((grip, 1), (respawn, 2), (air, 2), (dash, 1), (shield, 3));

            Assert.AreEqual(0.5f, p.WallSlideMultiplier, 1e-6);
            p.SetLevel(grip, 2);
            Assert.AreEqual(0f, p.WallSlideMultiplier, 1e-6, "niveau 2 = accroché");
            Assert.AreEqual(0f, p.RespawnDelayMultiplier, 1e-6);
            Assert.AreEqual(2, p.AirJumps);
            Assert.AreEqual(1, p.ExtraDashes);
            Assert.AreEqual(3, p.ShieldsPerLap);
        }

        [Test]
        public void Milestones_MultiplyValueEveryNLevels()
        {
            var flat = Def(UpgradeEffect.ScorePerLap, 5);
            flat.milestoneEvery = 5;
            flat.milestoneMultiplier = 2;

            Assert.AreEqual(20, flat.ValueAtLevel(4), 1e-9);   // 5 × 4
            Assert.AreEqual(50, flat.ValueAtLevel(5), 1e-9);   // 5 × 5 × 2
            Assert.AreEqual(90, flat.ValueAtLevel(9), 1e-9);   // 5 × 9 × 2 (un seul palier atteint)
            Assert.AreEqual(200, flat.ValueAtLevel(10), 1e-9); // 5 × 10 × 4
            Assert.AreEqual(5, flat.NextMilestoneLevel(0));
            Assert.AreEqual(10, flat.NextMilestoneLevel(5));

            var p = With((flat, 5));
            Assert.AreEqual(60, p.ScorePerLap, 1e-9); // 10 de base + 50
        }

        [Test]
        public void NextLevelGain_FollowsMilestones_AndScoreMultiplier()
        {
            var flat = Def(UpgradeEffect.ScorePerLap, 5);
            flat.milestoneEvery = 5;
            var p = With((flat, 4));
            Assert.AreEqual(30, p.NextLevelGain(flat), 1e-9);  // 20 → 50 : le palier
            p.SetLevel(flat, 5);
            Assert.AreEqual(10, p.NextLevelGain(flat), 1e-9);  // 50 → 60 : +5 × 2 après le palier

            var mult = Def(UpgradeEffect.ScoreMultiplier, 0.5f);
            var p2 = With((flat, 5), (mult, 2));               // score × 2
            Assert.AreEqual(20, p2.NextLevelGain(flat), 1e-9);

            var capped = Def(UpgradeEffect.AirJump, 1, max: 1);
            Assert.AreEqual(0, With((capped, 1)).NextLevelGain(capped), 1e-9, "au maximum");
        }

        [Test]
        public void Milestones_DisabledByDefault_AndRespectMaxLevel()
        {
            var plain = Def(UpgradeEffect.ScorePerLap, 5);
            Assert.AreEqual(50, plain.ValueAtLevel(10), 1e-9);
            Assert.AreEqual(-1, plain.NextMilestoneLevel(3));

            var capped = Def(UpgradeEffect.PerfectLapBonus, 0.1f, max: 4);
            capped.milestoneEvery = 5;
            Assert.AreEqual(-1, capped.NextMilestoneLevel(2), "palier au-delà du niveau max");
        }

        [Test]
        public void SetLevel_RespectsMaxLevel()
        {
            var air = Def(UpgradeEffect.AirJump, 1, 2);
            var p = With((air, 5));
            Assert.AreEqual(2, p.GetLevel(air));
        }

        [Test]
        public void Streak_IsSaved()
        {
            var p = With((Def(UpgradeEffect.StreakBonus, 0.1f, 5), 1));
            p.RegisterLap(new LapResult(10, true, Recording(10)));
            p.RegisterLap(new LapResult(10, true, Recording(10)));
            var loaded = new Progression(null);
            loaded.Load(SaveSystem.FromJson(SaveSystem.ToJson(p.ToSaveData())));
            Assert.AreEqual(2, loaded.Streak);
        }
    }
}
