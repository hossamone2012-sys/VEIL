using UnityEngine;

namespace VEIL.Abilities
{
    /// <summary>
    /// ABDO — Echo-Bearer ability: echo sight. Reveals invisible echo structures
    /// and traces recent memory paths for a short window.
    /// </summary>
    public class EchoSightAbility : AbilityBase
    {
        [SerializeField] private float echoDuration = 5f;
        [SerializeField] private float traceRadius = 9f;
        

        public float EchoWindowRemaining { get; private set; }

        protected override bool OnActivate(Player.VeilPlayer player)
        {
            EchoWindowRemaining = echoDuration;
            return true;
        }

        protected override void Update()
        {
            base.Update();
            if (EchoWindowRemaining > 0f) EchoWindowRemaining -= Time.deltaTime;
        }
    }
}
