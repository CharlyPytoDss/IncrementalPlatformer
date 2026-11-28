using System.Collections.Generic;
using Game.Core;
using Game.Loop;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>
    /// Fait apparaître les clones : des fantômes qui rejouent en boucle le meilleur tour du joueur,
    /// décalés dans le temps. Chaque tour terminé par un clone rapporte ScorePerLap × CloneMultiplier
    /// (clone champion : ScorePerLap × multiplicateur champion). L'upgrade "Accélérateur" les fait rejouer plus vite.
    /// Après un nouveau record, chaque clone passe au nouveau trajet à la fin de son tour en cours.
    ///
    /// Apparence : prefabs Assets/_Project/Prefabs/Characters/Clone et Clone_Champion (origine = pieds).
    /// Un clone n'a pas de collider actif : il ne touche rien et ne meurt pas.
    /// </summary>
    public class CloneManager : MonoBehaviour
    {
        [Tooltip("Prefab instancié pour chaque clone. Son origine correspond aux pieds du joueur.")]
        [SerializeField] GameObject clonePrefab;
        [Tooltip("Prefab du clone champion (upgrade 'Clone champion'). S'il est vide, le prefab normal est utilisé.")]
        [SerializeField] GameObject championPrefab;

        class Ghost
        {
            public Transform transform;
            public SpriteRenderer[] renderers;
            public LapRecording recording;
            public float time;
            public bool champion;
        }

        readonly List<Ghost> _ghosts = new();
        Ghost _champion;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var progression = gm.Progression;

            int desired = progression.ActiveCloneCount;
            if (desired != _ghosts.Count) Rebuild(desired, progression.BestLap);
            UpdateChampion(progression);

            float dt = Time.deltaTime * progression.CloneSpeedFactor;
            foreach (var g in _ghosts) Advance(g, dt, gm);
            if (_champion != null) Advance(_champion, dt, gm);
        }

        static void Advance(Ghost g, float dt, GameManager gm)
        {
            var best = gm.Progression.BestLap;
            g.time += dt;
            if (g.time >= g.recording.Duration)
            {
                g.time -= g.recording.Duration;
                gm.AddCloneLapScore(g.champion);
                if (g.recording != best)
                {
                    g.recording = best;
                    g.time = Mathf.Min(g.time, g.recording.Duration);
                }
            }
            Pose(g);
        }

        void UpdateChampion(Progression p)
        {
            if (p.ChampionActive && _champion == null)
            {
                _champion = CreateGhost(championPrefab != null ? championPrefab : clonePrefab, "Clone_Champion");
                _champion.champion = true;
                _champion.recording = p.BestLap;
                _champion.time = p.BestLap.Duration * 0.5f; // à l'opposé du premier clone
            }
            else if (!p.ChampionActive && _champion != null)
            {
                Destroy(_champion.transform.gameObject);
                _champion = null;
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
                _ghosts.Add(CreateGhost(clonePrefab, $"Clone_{_ghosts.Count:00}"));

            // Répartit les clones à intervalles réguliers sur la boucle.
            for (int i = 0; i < _ghosts.Count; i++)
            {
                _ghosts[i].recording = best;
                _ghosts[i].time = best.Duration * i / _ghosts.Count;
            }
        }

        Ghost CreateGhost(GameObject prefab, string name)
        {
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, transform);
            }
            else
            {
                Debug.LogWarning("[CloneManager] Aucun prefab de clone assigné.", this);
                go = new GameObject();
                go.transform.SetParent(transform, false);
            }
            go.name = name;

            // Un clone ne doit jamais interagir avec le niveau.
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;

            return new Ghost { transform = go.transform, renderers = go.GetComponentsInChildren<SpriteRenderer>() };
        }

        static void Pose(Ghost g)
        {
            g.recording.Evaluate(g.time, out var pos, out bool facingLeft, out _);
            g.transform.position = new Vector3(pos.x, pos.y, 0f);
            foreach (var sr in g.renderers) sr.flipX = facingLeft;
        }
    }
}
