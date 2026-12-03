using UnityEngine;

namespace VEIL.Player
{
    /// <summary>Drives the player Animator from live movement/combat state.</summary>
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimatorLink : MonoBehaviour
    {
        public string prefix = "hoss";
        [SerializeField] private float walkThreshold = 0.6f;
        [SerializeField] private float runThreshold = 4.2f;

        private VeilPlayer _player;
        private PlayerCombat _combat;
        private Animator _animator;
        private string _current;
        private float _lockTimer;

        private static readonly string[] States =
        {
            "idle", "walk", "run", "jump", "fall", "land", "dash", "climb", "attack", "hurt", "death", "ability", "cine"
        };

        private void Awake()
        {
            _player = GetComponent<VeilPlayer>();
            _combat = GetComponent<PlayerCombat>();
            _animator = GetComponent<Animator>();
            if (_combat != null) _combat.AttackStarted += _ => Lock("attack", 0.32f);
            if (_player != null)
            {
                _player.Dashed += () => Lock("dash", 0.22f);
                _player.Landed += () => Lock("land", 0.14f);
                _player.AirJumped += _ => Lock("jump", 0.2f);
                if (_player.Health != null)
                {
                    _player.Health.Damaged += (_, __) => Lock("hurt", 0.25f);
                    _player.Health.Died += () => Lock("death", 2.5f);
                }
            }
        }

        private void Lock(string state, float seconds)
        {
            _lockTimer = seconds;
            CrossFadeTo(state);
            if (state == "hurt") FlashHurt();
        }

        private void FlashHurt()
        {
            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null) Core.VeilTweens.Flash(sprite, new Color(1f, 0.45f, 0.4f, 1f), 0.25f);
        }

        private void CrossFadeTo(string state)
        {
            if (_current == state) return;
            string full = prefix + "_" + state;
            if (!HasState(full)) return;
            _current = state;
            _animator.CrossFade(full, 0.05f, 0);
        }

        private bool HasState(string name)
        {
            for (int i = 0; i < _animator.layerCount; i++)
            {
                if (_animator.HasState(0, Animator.StringToHash(name))) return true;
            }
            return false;
        }

        private void Update()
        {
            if (_player == null || _animator == null) return;

            if (_lockTimer > 0f)
            {
                _lockTimer -= Time.deltaTime;
                return;
            }

            if (_player.Health != null && _player.Health.IsDead)
            {
                CrossFadeTo("death");
                return;
            }

            if (_player.IsDashing) { CrossFadeTo("dash"); return; }
            if (_combat != null && _combat.IsAttacking) { CrossFadeTo("attack"); return; }
            if (_player.IsWallSliding) { CrossFadeTo("climb"); return; }

            if (!_player.IsGrounded)
            {
                CrossFadeTo(_player.Velocity.y > 0.4f ? "jump" : "fall");
                return;
            }

            float speed = Mathf.Abs(_player.Velocity.x);
            if (speed < walkThreshold) { CrossFadeTo("idle"); return; }
            CrossFadeTo(speed < runThreshold ? "walk" : "run");
        }
    }
}
