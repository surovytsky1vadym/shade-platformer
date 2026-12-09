using Shade.Enemies;
using UnityEngine;

namespace Shade.Audio
{
    /// <summary>
    /// Enemy sounds from <see cref="BaseEnemy.StateChanged"/> plus the read-only <see cref="BaseEnemy.StateName"/>
    /// (which also changes inside one state, e.g. a toad leaving the ground). Positional. Which voice an enemy has
    /// depends on its behaviour class: boar snorts when it winds up a charge, crow caws on swoop, toad croaks on jump.
    /// </summary>
    public class EnemyAudio : MonoBehaviour
    {
        public BaseEnemy enemy;
        private string _last = "";

        private void Awake()
        {
            if (enemy == null) enemy = GetComponent<BaseEnemy>();
        }

        private void OnEnable()
        {
            if (enemy != null) enemy.StateChanged += OnState;
        }

        private void OnDisable()
        {
            if (enemy != null) enemy.StateChanged -= OnState;
        }

        private void Update()
        {
            if (enemy != null) OnState(enemy.StateName);
        }

        private void OnState(string state)
        {
            if (state == _last) return;
            _last = state;
            Vector3 pos = transform.position;
            switch (state)
            {
                case "Hurt": AudioService.Play(SoundId.EnemyHit, pos); break;
                case "Death": AudioService.Play(SoundId.EnemyDeath, pos); break;
                case "ChargeWindup": AudioService.Play(SoundId.BoarSnort, pos); break;
                case "SwoopWindup": AudioService.Play(SoundId.CrowCaw, pos); break;
                case "Jump": AudioService.Play(SoundId.ToadJump, pos); break;
                case "Land": AudioService.Play(SoundId.ToadLand, pos); break;
            }
        }
    }
}
