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
    ///
    /// Apparence : prefab Assets/_Project/Prefabs/Characters/Clone (pivot = pieds du personnage).
    /// Le clone n'a pas de collider : il ne touche rien et ne meurt pas.
    /// </summary>
    public class CloneManager : MonoBehaviour
    {
        [Tooltip("Prefab instancié pour chaque clone. Son origine correspond aux pieds du joueur.")]
        [SerializeField] GameObject clonePrefab;

        class Ghost
        {
            public Transform transform;
            public SpriteRenderer[] renderers;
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
            GameObject go;
            if (clonePrefab != null)
            {
                go = Instantiate(clonePrefab, transform);
            }
            else
            {
                Debug.LogWarning("[CloneManager] Aucun prefab de clone assigné.", this);
                go = new GameObject();
                go.transform.SetParent(transform, false);
            }
            go.name = $"Clone_{index:00}";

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
