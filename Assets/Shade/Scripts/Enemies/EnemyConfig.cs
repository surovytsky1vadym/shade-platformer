using UnityEngine;

namespace Shade.Enemies
{
    /// <summary>Tuning shared by all enemy types. Each behaviour reads only the fields it needs.</summary>
    [CreateAssetMenu(menuName = "Shade/Enemy Config", fileName = "EnemyConfig")]
    public class EnemyConfig : ScriptableObject
    {
        [Header("Patrol")]
        public float patrolSpeed = 2.2f;
        public float acceleration = 25f;
        [Tooltip("Pause when turning around at an edge or wall.")]
        public float turnPause = 0.45f;

        [Header("Detection")]
        public float detectRange = 7f;
        [Tooltip("Target must be within this vertical distance to be noticed.")]
        public float detectHeight = 1.6f;
        public bool requireLineOfSight = true;

        [Header("Charge")]
        public float chargeWindup = 0.45f;
        public float chargeSpeed = 9f;
        public float chargeMaxDuration = 1.4f;
        public float chargeRecover = 0.8f;

        [Header("Jump to player")]
        public float jumpWindup = 0.35f;
        public float jumpAirTime = 0.62f;
        public float jumpMaxDistance = 5f;
        public float jumpCooldown = 1.1f;

        [Header("Physics")]
        [Tooltip("Rigidbody gravity scale for ground enemies (and flyers once dead).")]
        public float gravityScale = 3f;

        [Header("Flying")]
        public float flySpeed = 3f;
        public float bobAmplitude = 0.35f;
        public float bobFrequency = 1.6f;
        public float swoopSpeed = 8.5f;
        public float swoopWindup = 0.4f;
        public float swoopCooldown = 1.6f;
        [Tooltip("Flyer only swoops if the target is inside its leash range of the home route.")]
        public float leashRange = 6f;

        [Header("Health / combat")]
        [Min(1)] public int maxHealth = 1;
        [Tooltip("Slash from the front is blocked (clang); only a hit from behind kills. Ashigaru (shield), Boar (armored head).")]
        public bool frontArmored;

        [Header("Contact")]
        public bool bumpsPlayer = true;
        [Tooltip("Hearts removed from the player on contact.")]
        [Min(1)] public int contactDamage = 1;
    }
}
