using VEIL.Combat;
using UnityEngine;

namespace VEIL.Player
{
    /// <summary>Three-hit melee combo with startup/active/recovery timing and i-frame dash synergy.</summary>
    [RequireComponent(typeof(VeilPlayer))]
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private Hitbox attackHitbox;
        [SerializeField] private float[] comboDamage = { 1, 1, 2 };
        [SerializeField] private float startup = 0.08f;
        [SerializeField] private float activeTime = 0.12f;
        [SerializeField] private float recovery = 0.16f;
        [SerializeField] private float comboResetTime = 0.6f;
        [SerializeField] private float comboLungeSpeed = 3.5f;

        public int ComboIndex { get; private set; } = -1;
        public bool IsAttacking { get; private set; }
        public event System.Action<int> AttackStarted;
        public event System.Action<int> AttackLanded;

        private VeilPlayer _player;
        private Rigidbody2D _body;
        private float _phaseTimer;
        private float _comboTimer;
        private int _phase; // 0 idle, 1 startup, 2 active, 3 recovery
        private bool _landingRegistered;
        private int _landedCount;

        private void Awake()
        {
            _player = GetComponent<VeilPlayer>();
            _body = GetComponent<Rigidbody2D>();
            if (attackHitbox == null)
            {
                var go = new GameObject("AttackHitbox", typeof(BoxCollider2D), typeof(Hitbox));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0.8f, 0.1f, 0f);
                var box = go.GetComponent<BoxCollider2D>();
                box.size = new Vector2(1.4f, 1.0f);
                box.isTrigger = true;
                attackHitbox = go.GetComponent<Hitbox>();
            }
            attackHitbox.Team = Team.Player;
            attackHitbox.Deactivate();
            attackHitbox.HitLanded += OnHitLanded;
        }

        private void OnHitLanded(DamageInfo info, Combat.Hurtbox hurtbox)
        {
            _landedCount++;
            CombatFeedback.PlayImpact(hurtbox.transform.position, info, ComboIndex >= comboDamage.Length - 1);
            AttackLanded?.Invoke(ComboIndex);
        }

        public void RequestAttack()
        {
            if (IsAttacking || _comboTimer > 0f && ComboIndex >= comboDamage.Length - 1) return;
            ComboIndex = _comboTimer > 0f ? Mathf.Min(ComboIndex + 1, comboDamage.Length - 1) : 0;
            IsAttacking = true;
            _phase = 1;
            _phaseTimer = startup;
            AttackStarted?.Invoke(ComboIndex);
            _landedCount = 0;
            Audio.VeilAudioManager.Play("attack");
            attackHitbox.Damage = Mathf.RoundToInt(comboDamage[ComboIndex]);
            attackHitbox.Knockback = new Vector2(5f + ComboIndex * 2f, 2.5f);
            attackHitbox.DamageType = DamageType.Physical;
        }

        private void Update()
        {
            if (!IsAttacking) return;
            _phaseTimer -= Time.deltaTime;
            if (_phaseTimer > 0f) return;

            switch (_phase)
            {
                case 1: // startup -> active
                    _phase = 2;
                    _phaseTimer = activeTime;
                    attackHitbox.Activate(activeTime);
                    _body.AddForce(new Vector2(_player.Facing * comboLungeSpeed, 0f), ForceMode2D.Impulse);
                    break;
                case 2: // active -> recovery
                    _phase = 3;
                    _phaseTimer = recovery;
                    attackHitbox.Deactivate();
                    break;
                default: // recovery -> done
                    IsAttacking = false;
                    _phase = 0;
                    _comboTimer = comboResetTime;
                    break;
            }
        }

        private void LateUpdate()
        {
            if (_comboTimer > 0f) _comboTimer -= Time.deltaTime;
        }

        private void OnEnable()
        {
            // Track hits for combo feedback via hurtbox damage events on enemies is done by Health events;
            // simplest reliable feedback: count colliders hit through hitbox activation.
        }

        public void CancelAttack()
        {
            IsAttacking = false;
            _phase = 0;
            attackHitbox.Deactivate();
        }
    }
}
