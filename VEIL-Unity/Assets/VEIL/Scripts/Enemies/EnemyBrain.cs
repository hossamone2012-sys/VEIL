using VEIL.Combat;
using UnityEngine;

namespace VEIL.Enemies
{
    public enum EnemyState
    {
        Patrol,
        Detect,
        Chase,
        Attack,
        Hurt,
        Dead
    }

    /// <summary>
    /// Enemy state machine with perception, telegraphed attacks, hurt stagger and death.
    /// Concrete enemies override DoPatrol/DoChase/DoAttack/BeginAttack.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class EnemyBrain : MonoBehaviour
    {
        [Header("Perception")]
        [SerializeField] protected float detectRadius = 7f;
        [SerializeField] protected float attackRange = 1.6f;

        [Header("Movement")]
        [SerializeField] protected float patrolSpeed = 2f;
        [SerializeField] protected float chaseSpeed = 4.5f;
        [SerializeField] protected Transform edgeProbe;
        [SerializeField] protected LayerMask groundMask = ~0;

        [Header("Combat")]
        [SerializeField] protected float attackStartup = 0.35f;
        [SerializeField] protected float attackCooldown = 1.6f;
        [SerializeField] protected float hurtStaggerTime = 0.25f;

        public EnemyState State { get; protected set; } = EnemyState.Patrol;
        public int Facing { get; protected set; } = 1;

        protected Rigidbody2D Body;
        protected Health HealthComponent;
        protected Transform Player;
        protected float StateTimer;
        protected float AttackTimer;

        public event System.Action<EnemyState> StateEntered;
        public event System.Action Telegraphed;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            HealthComponent = GetComponent<Health>();
            HealthComponent.SetTeam(Team.Enemy);
            HealthComponent.Damaged += OnHurt;
            HealthComponent.Died += OnDead;
            StateEntered += OnStateAudio;
            ApplyNgPlusScaling();
            if (edgeProbe == null)
            {
                var go = new GameObject("EdgeProbe");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0.6f, -0.6f, 0f);
                edgeProbe = go.transform;
            }
        }

        /// <summary>NG+ tuning: faster patrols/chases and tougher health pools.</summary>
        private void ApplyNgPlusScaling()
        {
            float m = Progression.NewGamePlus.EnemyStatMultiplier;
            if (m <= 1f) return;
            patrolSpeed *= m;
            chaseSpeed *= m;
            if (HealthComponent != null)
                HealthComponent.SetMaxHealth(Mathf.CeilToInt(HealthComponent.MaxHealth * m));
        }

        protected virtual void OnDestroy()
        {
            if (HealthComponent != null)
            {
                HealthComponent.Damaged -= OnHurt;
                HealthComponent.Died -= OnDead;
            }
        }

        protected virtual void Start()
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) Player = playerObj.transform;
        }

        protected void SetState(EnemyState next)
        {
            if (State == next) return;
            State = next;
            StateTimer = 0f;
            StateEntered?.Invoke(next);
        }

        private void OnStateAudio(EnemyState entered)
        {
            switch (entered)
            {
                case EnemyState.Detect:
                    Audio.VeilAudioManager.Play("detect", transform.position);
                    Audio.VeilMusicDirector.NotifyCombatEngaged();
                    break;
                case EnemyState.Attack:
                    Audio.VeilAudioManager.Play("attack", transform.position);
                    break;
                case EnemyState.Patrol:
                    Audio.VeilMusicDirector.NotifyCombatDisengaged();
                    break;
            }
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            StateTimer += dt;
            AttackTimer -= dt;

            if (State == EnemyState.Dead || State == EnemyState.Hurt) return;

            float dist = Player != null ? Vector2.Distance(transform.position, Player.position) : float.MaxValue;
            switch (State)
            {
                case EnemyState.Patrol:
                    DoPatrol(dt);
                    if (dist <= detectRadius) SetState(EnemyState.Detect);
                    break;
                case EnemyState.Detect:
                    Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                    if (StateTimer >= 0.25f) SetState(dist <= detectRadius * 1.4f ? EnemyState.Chase : EnemyState.Patrol);
                    break;
                case EnemyState.Chase:
                    DoChase(dt);
                    if (dist <= attackRange && AttackTimer <= 0f) BeginAttack();
                    else if (dist > detectRadius * 1.8f) SetState(EnemyState.Patrol);
                    break;
                case EnemyState.Attack:
                    DoAttack(dt);
                    break;
            }
        }

        protected virtual void DoPatrol(float dt)
        {
            if (!GroundAhead())
            {
                Facing *= -1;
                Face(Facing);
                return;
            }
            Body.linearVelocity = new Vector2(Facing * patrolSpeed, Body.linearVelocity.y);
        }

        protected virtual void DoChase(float dt)
        {
            if (Player == null) return;
            int dir = transform.position.x < Player.position.x ? 1 : -1;
            Face(dir);
            if (!GroundAhead())
            {
                Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                return;
            }
            Body.linearVelocity = new Vector2(Facing * chaseSpeed, Body.linearVelocity.y);
        }

        protected virtual void DoAttack(float dt)
        {
            if (StateTimer >= attackStartup + 0.3f)
            {
                AttackTimer = attackCooldown;
                SetState(EnemyState.Chase);
            }
        }

        protected virtual void BeginAttack()
        {
            SetState(EnemyState.Attack);
            Telegraphed?.Invoke();
            ShowTelegraph();
        }

        private void ShowTelegraph()
        {
            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
                Core.VeilTweens.Flash(sprite, new Color(1f, 0.62f, 0.25f, 1f), attackStartup);
            Core.VeilTweens.PunchScale(this, 0.18f, attackStartup + 0.1f);
        }

        protected bool GroundAhead()
        {
            return Physics2D.OverlapCircle(edgeProbe.position, 0.15f, groundMask) != null;
        }

        protected void Face(int dir)
        {
            Facing = dir;
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (dir > 0 ? 1 : -1);
            transform.localScale = s;
        }

        protected virtual void OnHurt(DamageInfo info, int remaining)
        {
            Gameplay.VfxPool.Play("vfx_hit", info.SourcePosition, new Color(1f, 0.7f, 0.3f), 0.9f, 8, 18f);
            Body.linearVelocity = new Vector2(Mathf.Sign(transform.position.x - info.SourcePosition.x) * 3f, 2f);
            StartCoroutine(Stagger());
        }

        private System.Collections.IEnumerator Stagger()
        {
            var previous = State;
            SetState(EnemyState.Hurt);
            yield return new WaitForSeconds(hurtStaggerTime);
            if (State == EnemyState.Hurt) SetState(previous == EnemyState.Hurt ? EnemyState.Chase : previous);
        }

        protected virtual void OnDead()
        {
            SetState(EnemyState.Dead);
            Audio.VeilMusicDirector.NotifyCombatDisengaged();
            Audio.VeilAudioManager.Play("enemy_die", transform.position);
            Body.linearVelocity = Vector2.zero;
            foreach (var col in GetComponentsInChildren<Collider2D>()) col.enabled = false;
            Core.GameEvents.RaiseEnemyDefeated(this);
            StartCoroutine(FadeAndDestroy());
        }

        private System.Collections.IEnumerator FadeAndDestroy()
        {
            var renderer = GetComponentInChildren<SpriteRenderer>();
            float t = 0f;
            Color c = renderer != null ? renderer.color : Color.white;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                if (renderer != null)
                {
                    c.a = 1f - t / 0.6f;
                    renderer.color = c;
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
