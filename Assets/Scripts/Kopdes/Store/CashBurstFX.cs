using UnityEngine;

// Put this on the Particle System that sits on the CashRegister. Every positive cash change
// (a sale) emits a short green burst at the register. Costs and upgrades are negative deltas,
// so they are ignored and no red particles appear.
[RequireComponent(typeof(ParticleSystem))]
public class CashBurstFX : MonoBehaviour
{
    [Tooltip("Particles emitted per sale.")]
    public int particlesPerGain = 14;
    [Tooltip("Larger sales emit extra particles, one per this many currency units.")]
    public float cashPerExtraParticle = 500f;
    public int maxParticles = 40;

    ParticleSystem particles;

    void Awake() => particles = GetComponent<ParticleSystem>();

    void OnEnable() => CashEvents.OnCashChanged += HandleCash;
    void OnDisable() => CashEvents.OnCashChanged -= HandleCash;

    void HandleCash(float delta)
    {
        if (particles == null || delta <= 0f) return;

        int count = particlesPerGain;
        if (cashPerExtraParticle > 0f)
            count += Mathf.FloorToInt(delta / cashPerExtraParticle);

        particles.Emit(Mathf.Clamp(count, 1, maxParticles));
    }
}
