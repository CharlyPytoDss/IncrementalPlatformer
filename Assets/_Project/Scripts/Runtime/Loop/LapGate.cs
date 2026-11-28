using Game.Player;
using UnityEngine;

namespace Game.Loop
{
    public enum LapGateType
    {
        Start,
        Finish,
    }

    /// <summary>
    /// Zone trigger de départ ou d'arrivée de la boucle.
    /// Départ : le tour commence quand le joueur ressort de la ligne du côté du parcours.
    /// Si le joueur revient sur la ligne de départ pendant un tour (sans être passé par l'arrivée),
    /// le tour est annulé : pas de score, pas de record.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LapGate : MonoBehaviour
    {
        public LapGateType type;

        [Tooltip("Départ uniquement : coché si le parcours est à droite de la ligne (la boutique à gauche).")]
        public bool courseIsToTheRight = true;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        static bool IsPlayer(Collider other) => other.GetComponentInParent<PlayerController>() != null;

        void OnTriggerEnter(Collider other)
        {
            var lap = LapManager.Instance;
            if (lap == null || !IsPlayer(other)) return;

            if (type == LapGateType.Finish) lap.FinishLap();
            else if (lap.IsRunning) lap.CancelLap(); // retour sur le départ sans être passé par l'arrivée
        }

        void OnTriggerExit(Collider other)
        {
            var lap = LapManager.Instance;
            if (type != LapGateType.Start || lap == null || !IsPlayer(other)) return;

            // On ne démarre que si le joueur sort du côté du parcours (pas en retournant vers la boutique).
            float side = other.bounds.center.x - transform.position.x;
            if (courseIsToTheRight ? side > 0f : side < 0f) lap.StartLap();
        }
    }
}
