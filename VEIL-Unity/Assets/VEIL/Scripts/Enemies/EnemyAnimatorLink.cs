using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>Maps enemy AI state to animation states when the controller provides them.</summary>
    [RequireComponent(typeof(Animator))]
    public class EnemyAnimatorLink : MonoBehaviour
    {
        public string prefix = "enemy";

        private EnemyBrain _brain;
        private Animator _animator;
        private string _current;

        private void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            _animator = GetComponent<Animator>();
            if (_brain != null) _brain.StateEntered += _ => Refresh(true);
        }

        private void Update() => Refresh(false);

        private void Refresh(bool force)
        {
            if (_brain == null || _animator == null) return;
            string state;
            switch (_brain.State)
            {
                case EnemyState.Chase: state = "run"; break;
                case EnemyState.Attack: state = "attack"; break;
                case EnemyState.Hurt: state = "hurt"; break;
                case EnemyState.Dead: state = "death"; break;
                case EnemyState.Detect: state = "alert"; break;
                default: state = "idle"; break;
            }
            string full = prefix + "_" + state;
            if (!HasState(full)) full = prefix + "_idle";
            if (!HasState(full)) full = prefix;
            if (_current == full && !force) return;
            _current = full;
            _animator.CrossFade(full, 0.08f, 0);
        }

        private bool HasState(string name)
        {
            for (int i = 0; i < _animator.layerCount; i++)
                if (_animator.HasState(0, Animator.StringToHash(name))) return true;
            return false;
        }
    }
}
