using System.Collections.Generic;
using Game.Core;
using Game.Loop;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>
    /// Fait apparaître les clones : des fantômes qui rejouent en boucle le meilleur tour du joueur,
    /// décalés dans le temps. Chaque tour terminé par un clone rapporte ScorePerLap × CloneMultiplier.
    /// Après un nouveau record, chaque clone passe au nouveau trajet à la fin de son tour en cours.
    /// </summary>
    public class CloneManager : MonoBehaviour
    {
        [SerializeField] Sprite sprite;
        [SerializeField] Color color = new(0.45f, 0.85f, 1f, 0.55f);
        [Tooltip("Position du visuel par rapport au point enregistré (les pieds du joueur). Z > 0 = derrière le joueur.")]
        [SerializeField] Vector3 visualOffset = new(0f, 0.7f, 0.3f);
        [SerializeField] Vector3 visualScale = new(0.7f, 1.4f, 1f);

        class Ghost
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public LapRecording recording;
            public float time;
        }

        readonly List<Ghost> _ghosts = new();

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var progression = gm.Progression;

            int desired = progression.ActiveCloneCount;
            if (desired != _ghosts.Count) Rebuild(desired, progression.BestLap);

            foreach (var g in _ghosts)
            {
                g.time += Time.deltaTime;
                if (g.time >= g.recording.Duration)
                {
                    g.time -= g.recording.Duration;
                    gm.AddCloneLapScore();
                    if (g.recording != progression.BestLap)
                    {
                        g.recording = progression.BestLap;
                        g.time = Mathf.Min(g.time, g.recording.Duration);
                    }
                }
                Pose(g);
            }
        }

        void Rebuild(int count, LapRecording best)
        {
            while (_ghosts.Count > count)
            {
                var last = _ghosts[^1];
                Destroy(last.transform.gameObject);
                _ghosts.RemoveAt(_ghosts.Count - 1);
            }
            while (_ghosts.Count < count)
                _ghosts.Add(CreateGhost(_ghosts.Count));

            // Répartit les clones à intervalles réguliers sur la boucle.
            for (int i = 0; i < _ghosts.Count; i++)
            {
                _ghosts[i].recording = best;
                _ghosts[i].time = best.Duration * i / _ghosts.Count;
            }
        }

        Ghost CreateGhost(int index)
        {
            var go = new GameObject($"Clone_{index:00}");
            go.transform.SetParent(transform, false);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = visualOffset;
            visual.transform.localScale = visualScale;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            return new Ghost { transform = go.transform, renderer = sr };
        }

        static void Pose(Ghost g)
        {
            g.recording.Evaluate(g.time, out var pos, out bool facingLeft, out _);
            g.transform.position = new Vector3(pos.x, pos.y, 0f);
            g.renderer.flipX = facingLeft;
        }
    }
}
