using System.Collections.Generic;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Ce que fait le personnage, vu par l'animation. La valeur (0 à 6) est envoyée au paramètre « State » de l'Animator.
    /// ⚠️ Ne change pas les numéros : les transitions de l'Animator Controller les utilisent.
    /// </summary>
    public enum CharacterAnim
    {
        Idle = 0,      // au sol, immobile
        Run = 1,       // au sol, en courant
        Jump = 2,      // en l'air, en montant
        Fall = 3,      // en l'air, en descendant
        WallSlide = 4, // accroché à un mur
        Dash = 5,      // pendant un dash
        Glide = 6,     // en planant
    }

    /// <summary>
    /// Envoie l'état du personnage à un Animator Unity, à chaque image.
    /// Paramètres reconnus (ceux absents de l'Animator Controller sont simplement ignorés) :
    ///   State (int, voir <see cref="CharacterAnim"/>), SpeedX (float, vitesse horizontale, toujours positive),
    ///   SpeedY (float, vitesse verticale), Grounded (bool, au sol),
    ///   RunSpeed (float, 1 = vitesse normale : à mettre en « Multiplier » de l'état de course pour que les jambes suivent).
    /// Utilisé par le joueur (<see cref="PlayerVisual"/>) et par les clones.
    /// </summary>
    public class CharacterAnimatorDriver
    {
        public const string StateParam = "State";
        public const string SpeedXParam = "SpeedX";
        public const string SpeedYParam = "SpeedY";
        public const string GroundedParam = "Grounded";
        public const string RunSpeedParam = "RunSpeed";

        static readonly int StateHash = Animator.StringToHash(StateParam);
        static readonly int SpeedXHash = Animator.StringToHash(SpeedXParam);
        static readonly int SpeedYHash = Animator.StringToHash(SpeedYParam);
        static readonly int GroundedHash = Animator.StringToHash(GroundedParam);
        static readonly int RunSpeedHash = Animator.StringToHash(RunSpeedParam);

        /// <summary>Vitesse horizontale à partir de laquelle on passe d'Immobile à Course.</summary>
        public const float RunThreshold = 0.5f;

        readonly Animator _animator;
        RuntimeAnimatorController _controller;
        readonly HashSet<int> _params = new();

        public Animator Animator => _animator;

        public CharacterAnimatorDriver(Animator animator) => _animator = animator;

        /// <summary>Choisit l'animation d'après l'état du contrôleur et la vitesse.</summary>
        public static CharacterAnim Resolve(PlayerState state, Vector2 velocity) => state switch
        {
            PlayerState.Dashing => CharacterAnim.Dash,
            PlayerState.WallSliding => CharacterAnim.WallSlide,
            PlayerState.Gliding => CharacterAnim.Glide,
            PlayerState.Grounded => Mathf.Abs(velocity.x) > RunThreshold ? CharacterAnim.Run : CharacterAnim.Idle,
            _ => velocity.y > 0.1f ? CharacterAnim.Jump : CharacterAnim.Fall,
        };

        /// <summary>Multiplicateur de vitesse de la course (1 à la vitesse de référence).</summary>
        public static float RunSpeedFor(float speedX, float referenceRunSpeed) =>
            Mathf.Clamp(Mathf.Abs(speedX) / Mathf.Max(0.1f, referenceRunSpeed), 0.3f, 3f);

        /// <summary>Met à jour les paramètres de l'Animator. Sans Animator ou sans Controller, ne fait rien.</summary>
        public void Apply(PlayerState state, Vector2 velocity, float referenceRunSpeed = 7f)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            RefreshParameters();

            var anim = Resolve(state, velocity);
            if (_params.Contains(StateHash)) _animator.SetInteger(StateHash, (int)anim);
            if (_params.Contains(SpeedXHash)) _animator.SetFloat(SpeedXHash, Mathf.Abs(velocity.x));
            if (_params.Contains(SpeedYHash)) _animator.SetFloat(SpeedYHash, velocity.y);
            if (_params.Contains(GroundedHash)) _animator.SetBool(GroundedHash, state == PlayerState.Grounded);
            if (_params.Contains(RunSpeedHash))
                _animator.SetFloat(RunSpeedHash, anim == CharacterAnim.Run ? RunSpeedFor(velocity.x, referenceRunSpeed) : 1f);
        }

        // On ne règle que les paramètres qui existent : sinon Unity affiche un avertissement à chaque image.
        void RefreshParameters()
        {
            if (_controller == _animator.runtimeAnimatorController) return;
            _controller = _animator.runtimeAnimatorController;
            _params.Clear();
            foreach (var p in _animator.parameters) _params.Add(p.nameHash);
        }
    }
}
