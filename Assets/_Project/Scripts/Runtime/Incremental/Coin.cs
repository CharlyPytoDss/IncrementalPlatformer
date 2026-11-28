using Game.Player;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>
    /// Pièce à ramasser sur la boucle (upgrade "Pièces bonus"). Seules les pièces dont
    /// l'ordre est ≤ au niveau de l'upgrade apparaissent. Elles réapparaissent à chaque début de tour.
    /// Chaque pièce ramassée pendant un tour augmente le score de ce tour (voir GameConfig).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Coin : MonoBehaviour
    {
        [Tooltip("Ordre d'apparition : la pièce 1 apparaît au niveau 1 de l'upgrade, la pièce 2 au niveau 2, etc.")]
        [Min(1)] public int order = 1;
        [Tooltip("Partie visuelle (cachée quand la pièce est ramassée ou pas encore débloquée).")]
        [SerializeField] GameObject visual;
        [SerializeField] float spinSpeed = 180f;
        [Tooltip("Vitesse à laquelle la pièce vole vers le joueur avec l'aimant.")]
        [SerializeField] float magnetSpeed = 14f;

        Collider _collider;
        Vector3 _home;
        bool _available;

        public bool Available => _available;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Awake()
        {
            _collider = GetComponent<Collider>();
            _home = transform.position;
        }

        /// <summary>Remet la pièce à sa place, visible ou non.</summary>
        public void SetAvailable(bool available)
        {
            _available = available;
            transform.position = _home;
            _collider.enabled = available;
            if (visual != null) visual.SetActive(available);
        }

        void Update()
        {
            if (!_available) return;
            if (visual != null) visual.transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            var manager = CoinManager.Instance;
            if (manager == null || manager.Player == null || manager.MagnetRange <= 0f) return;
            Vector3 target = manager.Player.position + Vector3.up * 0.7f;
            if ((target - transform.position).sqrMagnitude <= manager.MagnetRange * manager.MagnetRange)
                transform.position = Vector3.MoveTowards(transform.position, target, magnetSpeed * Time.deltaTime);
        }

        void OnTriggerEnter(Collider other)
        {
            if (!_available || other.GetComponentInParent<PlayerController>() == null) return;
            SetAvailable(false);
            CoinManager.Instance?.Collect(this);
        }
    }
}
