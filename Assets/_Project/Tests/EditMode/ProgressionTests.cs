using System.Collections.Generic;
using Game.Core;
using Game.Incremental;
using Game.Loop;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class ProgressionTests
    {
        readonly List<Object> _created = new();

        UpgradeDefinition Def(string id, UpgradeEffect effect, float value, double cost, double growth = 1.5, int max = 0)
        {
            var d = ScriptableObject.CreateInstance<UpgradeDefinition>();
            d.id = id;
            d.effect = effect;
            d.valuePerLevel = value;
            d.baseCost = cost;
            d.costGrowth = growth;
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

        static LapRecording Recording(float duration, float interval = 0.02f)
        {
            var r = new LapRecording(interval);
            int n = Mathf.RoundToInt(duration / interval) + 1;
            for (int i = 0; i < n; i++) r.AddSample(new Vector2(i * interval, 0f), false, 0);
            return r;
        }

        [Test]
        public void Cost_GrowsGeometrically_AndRounds()
        {
            var d = Def("a", UpgradeEffect.ScorePerLap, 5, 20, 1.55);
            Assert.AreEqual(20, d.CostForLevel(0));
            Assert.AreEqual(31, d.CostForLevel(1)); // 31.0
            Assert.AreEqual(48, d.CostForLevel(2)); // 48.05
        }

        [Test]
        public void TryBuy_FailsWithoutScore_SucceedsWithScore()
        {
            var d = Def("a", UpgradeEffect.ScorePerLap, 5, 20);
            var p = new Progression(new[] { d });

            Assert.IsFalse(p.TryBuy(d));
            p.AddScore(25);
            Assert.IsTrue(p.TryBuy(d));
            Assert.AreEqual(5, p.Score, 1e-9);
            Assert.AreEqual(1, p.GetLevel(d));
            Assert.AreEqual(15, p.ScorePerLap, 1e-9);
        }

        [Test]
        public void MaxLevel_PreventsFurtherPurchases()
        {
            var d = Def("wj", UpgradeEffect.UnlockWallJump, 1, 10, 1, max: 1);
            var p = new Progression(new[] { d });
            p.AddScore(1000);

            Assert.IsFalse(p.HasWallJump);
            Assert.IsTrue(p.TryBuy(d));
            Assert.IsTrue(p.HasWallJump);
            Assert.IsTrue(p.IsMaxed(d));
            Assert.IsFalse(p.TryBuy(d));
            Assert.AreEqual(990, p.Score, 1e-9);
        }

        [Test]
        public void CloneValues_UseBaseMultiplierOfTenPercent()
        {
            var clone = Def("clone", UpgradeEffect.AddClone, 1, 1, 1);
            var mult = Def("mult", UpgradeEffect.CloneMultiplier, 0.05f, 1, 1);
            var p = new Progression(new[] { clone, mult }, baseScorePerLap: 10, baseCloneMultiplier: 0.1);
            p.AddScore(100);

            Assert.AreEqual(1.0, p.CloneScorePerLap, 1e-6);
            p.TryBuy(clone);
            p.TryBuy(clone);
            p.TryBuy(mult);
            Assert.AreEqual(2, p.CloneCount);
            Assert.AreEqual(0.15, p.CloneMultiplier, 1e-6);
            Assert.AreEqual(1.5, p.CloneScorePerLap, 1e-6);
        }

        [Test]
        public void Clones_InactiveUntilACleanLapExists()
        {
            var clone = Def("clone", UpgradeEffect.AddClone, 1, 0, 1);
            var p = new Progression(new[] { clone });
            p.TryBuy(clone);

            Assert.AreEqual(1, p.CloneCount);
            Assert.AreEqual(0, p.ActiveCloneCount);

            p.RegisterLap(new LapResult(10f, true, Recording(10f)));
            Assert.AreEqual(1, p.ActiveCloneCount);
            Assert.AreEqual(1.0 / 10.0, p.CloneScorePerSecond, 1e-3); // 10 × 0.1 par tour de 10 s
        }

        [Test]
        public void RegisterLap_AddsScore_AndTracksBestCleanLapOnly()
        {
            var p = new Progression(null, baseScorePerLap: 10);

            var first = new LapResult(30f, true, Recording(30f));
            p.RegisterLap(first);
            Assert.IsTrue(first.NewRecord);
            Assert.AreEqual(10, first.ScoreGained, 1e-9);
            Assert.AreEqual(30f, p.BestLapTime);

            var dirty = new LapResult(20f, false, Recording(20f));
            p.RegisterLap(dirty);
            Assert.IsFalse(dirty.NewRecord, "un tour avec une mort ne peut pas être un record");
            Assert.AreEqual(30f, p.BestLapTime);
            Assert.AreEqual(20, p.Score, 1e-9, "mais il rapporte quand même du score");

            var slower = new LapResult(35f, true, Recording(35f));
            p.RegisterLap(slower);
            Assert.IsFalse(slower.NewRecord);

            var faster = new LapResult(25f, true, Recording(25f));
            int version = p.BestLapVersion;
            p.RegisterLap(faster);
            Assert.IsTrue(faster.NewRecord);
            Assert.AreEqual(25f, p.BestLapTime);
            Assert.AreSame(faster.Recording, p.BestLap);
            Assert.Greater(p.BestLapVersion, version);
            Assert.AreEqual(4, p.LapsCompleted);
        }

        [Test]
        public void SaveData_RoundTripsThroughJson()
        {
            var a = Def("a", UpgradeEffect.ScorePerLap, 5, 10, 1);
            var b = Def("b", UpgradeEffect.UnlockDash, 1, 10, 1, 1);
            var p = new Progression(new[] { a, b });
            p.AddScore(100);
            p.TryBuy(a);
            p.TryBuy(a);
            p.TryBuy(b);
            p.RegisterLap(new LapResult(12.5f, true, Recording(12.5f)));

            string json = SaveSystem.ToJson(p.ToSaveData());
            var loaded = new Progression(new[] { a, b });
            loaded.Load(SaveSystem.FromJson(json));

            Assert.AreEqual(p.Score, loaded.Score, 1e-9);
            Assert.AreEqual(2, loaded.GetLevel(a));
            Assert.IsTrue(loaded.HasDash);
            Assert.AreEqual(12.5f, loaded.BestLapTime, 1e-4);
            Assert.IsNotNull(loaded.BestLap);
            Assert.AreEqual(p.BestLap.Count, loaded.BestLap.Count);
            Assert.AreEqual(1, loaded.LapsCompleted);
        }

        [Test]
        public void SaveData_WithoutBestLap_LoadsAsNoRecord()
        {
            var p = new Progression(null);
            p.AddScore(42);
            var loaded = new Progression(null);
            loaded.Load(SaveSystem.FromJson(SaveSystem.ToJson(p.ToSaveData())));

            Assert.AreEqual(42, loaded.Score, 1e-9);
            Assert.IsNull(loaded.BestLap);
            Assert.Less(loaded.BestLapTime, 0f);
        }
    }
}
