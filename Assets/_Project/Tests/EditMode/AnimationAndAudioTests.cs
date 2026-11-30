using Game.Core;
using Game.Player;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Choix de l'animation envoyée à l'Animator, vitesse de course, et sons.</summary>
    public class AnimationAndAudioTests
    {
        [Test]
        public void Resolve_PicksAnimationFromStateAndVelocity()
        {
            Assert.AreEqual(CharacterAnim.Idle, CharacterAnimatorDriver.Resolve(PlayerState.Grounded, Vector2.zero));
            Assert.AreEqual(CharacterAnim.Run, CharacterAnimatorDriver.Resolve(PlayerState.Grounded, new Vector2(5, 0)));
            Assert.AreEqual(CharacterAnim.Run, CharacterAnimatorDriver.Resolve(PlayerState.Grounded, new Vector2(-5, 0)), "vers la gauche aussi");
            Assert.AreEqual(CharacterAnim.Jump, CharacterAnimatorDriver.Resolve(PlayerState.Airborne, new Vector2(0, 3)));
            Assert.AreEqual(CharacterAnim.Fall, CharacterAnimatorDriver.Resolve(PlayerState.Airborne, new Vector2(0, -3)));
            Assert.AreEqual(CharacterAnim.WallSlide, CharacterAnimatorDriver.Resolve(PlayerState.WallSliding, Vector2.down));
            Assert.AreEqual(CharacterAnim.Dash, CharacterAnimatorDriver.Resolve(PlayerState.Dashing, Vector2.right));
            Assert.AreEqual(CharacterAnim.Glide, CharacterAnimatorDriver.Resolve(PlayerState.Gliding, Vector2.down));
        }

        [Test]
        public void StateValues_MatchTheAnimatorControllerConditions()
        {
            // Les transitions de Player.controller testent State == ces valeurs : elles ne doivent pas changer.
            Assert.AreEqual(0, (int)CharacterAnim.Idle);
            Assert.AreEqual(1, (int)CharacterAnim.Run);
            Assert.AreEqual(2, (int)CharacterAnim.Jump);
            Assert.AreEqual(3, (int)CharacterAnim.Fall);
            Assert.AreEqual(4, (int)CharacterAnim.WallSlide);
            Assert.AreEqual(5, (int)CharacterAnim.Dash);
            Assert.AreEqual(6, (int)CharacterAnim.Glide);
        }

        [Test]
        public void RunSpeed_FollowsPlayerSpeed_AndIsClamped()
        {
            Assert.AreEqual(1f, CharacterAnimatorDriver.RunSpeedFor(7f, 7f), 1e-5);
            Assert.AreEqual(1.5f, CharacterAnimatorDriver.RunSpeedFor(-10.5f, 7f), 1e-5);
            Assert.AreEqual(0.3f, CharacterAnimatorDriver.RunSpeedFor(0.1f, 7f), 1e-5, "minimum");
            Assert.AreEqual(3f, CharacterAnimatorDriver.RunSpeedFor(100f, 7f), 1e-5, "maximum");
        }

        [Test]
        public void Driver_WithoutAnimator_DoesNothing()
        {
            var driver = new CharacterAnimatorDriver(null);
            Assert.DoesNotThrow(() => driver.Apply(PlayerState.Grounded, Vector2.right));
        }

        [Test]
        public void SoundEffect_EmptyPicksNothing()
        {
            var sound = new SoundEffect();
            Assert.IsTrue(sound.IsEmpty);
            Assert.IsNull(sound.PickClip());
        }
    }
}
