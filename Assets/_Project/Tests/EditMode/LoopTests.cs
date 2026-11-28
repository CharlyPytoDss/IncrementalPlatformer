using System.Collections.Generic;
using Game.Core;
using Game.Incremental;
using Game.Loop;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Plusieurs boucles (niveaux) : score par boucle, records séparés, clones par niveau, sauvegarde.</summary>
    public class LoopTests
    {
        readonly List<Object> _created = new();

        UpgradeDefinition Clone(string id, int loop)
        {
            var d = ScriptableObject.CreateInstance<UpgradeDefinition>();
            d.id = id;
            d.effect = UpgradeEffect.AddClone;
            d.valuePerLevel = 1;
            d.costGrowth = 1;
            d.loop = loop;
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

        static Progression NewProgression(params UpgradeDefinition[] upgrades)
        {
            var p = new Progression(upgrades, baseScorePerLap: 10, baseCloneMultiplier: 0.2);
            p.SetLoopMultipliers(new[] { 1.0, 5.0 });
            return p;
        }

        [Test]
        public void Level2Laps_AreWorthTheLoopMultiplier()
        {
            var p = NewProgression();
            Assert.AreEqual(10, p.ScorePerLapFor(0), 1e-9);
            Assert.AreEqual(50, p.ScorePerLapFor(1), 1e-9);

            var lap = new LapResult(20, false, Recording(20), loop: 1);
            p.RegisterLap(lap);
            Assert.AreEqual(50, lap.ScoreGained, 1e-9);
        }

        [Test]
        public void Records_AreSeparatePerLoop()
        {
            var p = NewProgression();
            p.RegisterLap(new LapResult(10, true, Recording(10), loop: 0));
            var level2 = new LapResult(30, true, Recording(30), loop: 1);
            p.RegisterLap(level2);

            Assert.IsTrue(level2.NewRecord, "premier tour du niveau 2 = record, même s'il est plus lent que le niveau 1");
            Assert.AreEqual(10f, p.GetBestLapTime(0), 1e-4);
            Assert.AreEqual(30f, p.GetBestLapTime(1), 1e-4);
            Assert.AreEqual(10f, p.BestLapTime, 1e-4, "BestLapTime = niveau 1");
        }

        [Test]
        public void Clones_BelongToTheirLevel_AndNeedARecordThere()
        {
            var c1 = Clone("clone", 0);
            var c2 = Clone("clone_lvl2", 1);
            var p = NewProgression(c1, c2);
            p.SetLevel(c1, 2);
            p.SetLevel(c2, 1);

            Assert.AreEqual(3, p.CloneCount);
            Assert.AreEqual(2, p.CloneCountFor(0));
            Assert.AreEqual(1, p.CloneCountFor(1));
            Assert.AreEqual(0, p.ActiveCloneCount, "aucun record : aucun clone actif");

            p.RegisterLap(new LapResult(10, true, Recording(10), loop: 0));
            Assert.AreEqual(2, p.ActiveCloneCount, "seuls les clones du niveau 1 ont un trajet");

            p.RegisterLap(new LapResult(20, true, Recording(20), loop: 1));
            Assert.AreEqual(3, p.ActiveCloneCount);
            // Niveau 1 : 2 × (10 × 0.2) / 10 s = 0.4 /s ; niveau 2 : 1 × (50 × 0.2) / 20 s = 0.5 /s
            Assert.AreEqual(0.9, p.CloneScorePerSecond, 1e-3);
            Assert.AreEqual(10, p.CloneScorePerLapFor(1), 1e-9);
        }

        [Test]
        public void LoopRecords_AreSaved()
        {
            var p = NewProgression();
            p.RegisterLap(new LapResult(12, true, Recording(12), loop: 0));
            p.RegisterLap(new LapResult(25, true, Recording(25), loop: 1));

            var loaded = NewProgression();
            loaded.Load(SaveSystem.FromJson(SaveSystem.ToJson(p.ToSaveData())));
            Assert.AreEqual(12f, loaded.GetBestLapTime(0), 1e-3);
            Assert.AreEqual(25f, loaded.GetBestLapTime(1), 1e-3);
            Assert.IsNotNull(loaded.GetBestLap(1));
        }

        [Test]
        public void OldSave_WithoutLoopRecords_StillLoads()
        {
            var data = new SaveData { score = 5, bestLapTime = 9f, bestLap = Recording(9), loopRecords = null };
            var p = NewProgression();
            p.Load(data);
            Assert.AreEqual(9f, p.GetBestLapTime(0), 1e-3);
            Assert.Less(p.GetBestLapTime(1), 0f);
        }
    }
}
