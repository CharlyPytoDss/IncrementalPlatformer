using System.Collections.Generic;
using Game.Core;
using Game.Loop;
using Game.Player;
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
    /// Animation : l'Animator du prefab du clone, ou à défaut l'Animator Controller du joueur. Il reçoit les mêmes
    /// paramètres que celui du joueur (State, SpeedX...), d'après l'état enregistré pendant le meilleur tour.
    /// Un clone n'a pas de collider actif : il ne touche rien et ne meurt pas.
    /// Chaque boucle (niveau) a ses propres clones (upgrades +1 Clone dont le champ Loop vaut cette boucle),
    /// qui rejouent le record de cette boucle. Le clone champion rejoue le niveau 1.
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
            public int loop;
            public CharacterAnimatorDriver animator;
            public Vector2 lastPos;
            public bool hasLastPos;
        }

        /// <summary>Clones de chaque boucle (index = numéro de la boucle).</summary>
        readonly List<List<Ghost>> _ghosts = new();
        Ghost _champion;
        RuntimeAnimatorController _playerController;
        float _referenceRunSpeed = 7f;

        void Start()
        {
            // Les clones sans Animator dans leur prefab reprennent l'Animator Controller du joueur.
            var visual = FindAnyObjectByType<PlayerVisual>();
            if (visual != null)
            {
                _playerController = visual.AnimatorController;
                _referenceRunSpeed = visual.ReferenceRunSpeed;
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var progression = gm.Progression;

            while (_ghosts.Count < progression.LoopCount) _ghosts.Add(new List<Ghost>());
            for (int loop = 0; loop < _ghosts.Count; loop++)
            {
                int desired = progression.ActiveCloneCountFor(loop);
                if (desired != _ghosts[loop].Count) Rebuild(loop, desired, progression.GetBestLap(loop));
            }
            UpdateChampion(progression);

            float dt = Time.deltaTime * progression.CloneSpeedFactor;
            foreach (var list in _ghosts)
                foreach (var g in list) Advance(g, dt, gm);
            if (_champion != null) Advance(_champion, dt, gm);
        }

        void Advance(Ghost g, float dt, GameManager gm)
        {
            var best = gm.Progression.GetBestLap(g.loop);
            g.time += dt;
            if (g.time >= g.recording.Duration)
            {
                g.time -= g.recording.Duration;
                gm.AddCloneLapScore(g.loop, g.champion);
                if (g.recording != best)
                {
                    g.recording = best;
                    g.time = Mathf.Min(g.time, g.recording.Duration);
                }
            }
            Pose(g, dt);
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

        void Rebuild(int loop, int count, LapRecording best)
        {
            var ghosts = _ghosts[loop];
            while (ghosts.Count > count)
            {
                var last = ghosts[^1];
                Destroy(last.transform.gameObject);
                ghosts.RemoveAt(ghosts.Count - 1);
            }
            while (ghosts.Count < count)
            {
                var g = CreateGhost(clonePrefab, $"Clone_N{loop + 1}_{ghosts.Count:00}");
                g.loop = loop;
                ghosts.Add(g);
            }
            if (best == null) return;

            // Répartit les clones à intervalles réguliers sur la boucle.
            for (int i = 0; i < ghosts.Count; i++)
            {
                ghosts[i].recording = best;
                ghosts[i].time = best.Duration * i / ghosts.Count;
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

            var renderers = go.GetComponentsInChildren<SpriteRenderer>();
            var animator = go.GetComponentInChildren<Animator>();
            if (animator == null && _playerController != null && renderers.Length > 0)
            {
                // Animator ajouté sur l'objet du sprite : les clips d'exemple animent le Sprite Renderer de cet objet.
                animator = renderers[0].gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = _playerController;
            }
            return new Ghost
            {
                transform = go.transform,
                renderers = renderers,
                animator = new CharacterAnimatorDriver(animator),
            };
        }

        void Pose(Ghost g, float dt)
        {
            g.recording.Evaluate(g.time, out var pos, out bool facingLeft, out byte state);
            g.transform.position = new Vector3(pos.x, pos.y, 0f);

            // Vitesse déduite du déplacement (un saut de position = retour au début du tour : on l'ignore).
            Vector2 velocity = g.hasLastPos && dt > 0f ? (pos - g.lastPos) / dt : Vector2.zero;
            if (velocity.sqrMagnitude > 60f * 60f) velocity = Vector2.zero;
            g.lastPos = pos;
            g.hasLastPos = true;

            // Même animation que le joueur au même moment de son tour, accélérée avec les clones rapides.
            var animator = g.animator.Animator;
            if (animator != null) animator.speed = GameManager.Instance != null ? GameManager.Instance.Progression.CloneSpeedFactor : 1f;
            g.animator.Apply((PlayerState)state, velocity, _referenceRunSpeed);

            foreach (var sr in g.renderers) sr.flipX = facingLeft;
        }
    }
}
