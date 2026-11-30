using UnityEngine;

// Drives one outdoor rain Particle System from today's rolled weather. The rate follows the
// event's severity tier (the same field the fog system uses), so light rain is a drizzle and
// storming is a downpour. Clear days ease the rate to zero and the emitter goes quiet.
[RequireComponent(typeof(ParticleSystem))]
public class RainParticleController : MonoBehaviour
{
    public DayManager dayManager;
    public ParticleSystem rainSystem;

    [Header("Emission rate (particles per second) by severity")]
    public float clearRate = 0f;
    public float lightRainRate = 300f;
    public float rainRate = 700f;
    public float heavyRainRate = 1400f;
    public float stormRate = 2500f;

    [Tooltip("How quickly the emission rate changes, in particles per second.")]
    public float rateChangePerSecond = 1500f;

    [Header("Follow camera - keeps a large rain volume around the player")]
    public bool followCamera = true;
    public Camera targetCamera; // falls back to Camera.main
    public Terrain terrain;     // falls back to Terrain.activeTerrain, used to keep the volume above ground
    public float centerHeightAboveGround = 35f;

    [Header("Keep the store dry - drops inside this volume are removed")]
    public bool keepStoreDry = true;
    public Transform store; // found automatically on StoreSceneController if left empty
    public Vector2 storeFootprintHalfSize = new Vector2(5f, 5f); // half width/depth of the building
    public float roofHeightAboveStore = 4f;                      // drops below this inside the footprint are killed

    ParticleSystem.EmissionModule emission;
    ParticleSystem.Particle[] particleBuffer;
    float currentRate;

    void Awake()
    {
        if (rainSystem == null) rainSystem = GetComponent<ParticleSystem>();
        emission = rainSystem.emission;
        currentRate = clearRate;
        emission.rateOverTime = currentRate;
    }

    void Start()
    {
        if (store == null)
        {
            StoreSceneController storeRoot = FindFirstObjectByType<StoreSceneController>();
            if (storeRoot != null) store = storeRoot.transform;
        }
    }

    void Update()
    {
        if (dayManager == null) return;

        WeatherEventData ev = dayManager.CurrentWeatherEvent;
        float target = clearRate;

        if (ev != null && ev.isRainType)
        {
            switch (ev.rainFogTier)
            {
                case WeatherEventData.RainFogTier.LightRain: target = lightRainRate; break;
                case WeatherEventData.RainFogTier.Rain: target = rainRate; break;
                case WeatherEventData.RainFogTier.HeavyRain: target = heavyRainRate; break;
                case WeatherEventData.RainFogTier.Storming: target = stormRate; break;
            }

            // Only start raining from the hour the event actually triggers, matching the traffic effect.
            if (dayManager.clock != null && dayManager.CurrentEventTriggerHour >= 0 &&
                dayManager.clock.currentHour < dayManager.CurrentEventTriggerHour)
                target = clearRate;
        }

        currentRate = Mathf.MoveTowards(currentRate, target, rateChangePerSecond * Time.deltaTime);
        emission.rateOverTime = currentRate;
    }

    // Moves the emitter with the camera horizontally and keeps its box centred well above the
    // ground. Because the Particle System simulates in World space, drops already in flight stay
    // where they fell while the spawn volume slides to follow the view.
    void LateUpdate()
    {
        if (followCamera)
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam != null)
            {
                if (terrain == null) terrain = Terrain.activeTerrain;

                Vector3 pos = transform.position;
                pos.x = cam.transform.position.x;
                pos.z = cam.transform.position.z;
                pos.y = terrain != null
                    ? terrain.SampleHeight(new Vector3(pos.x, 0f, pos.z)) + terrain.transform.position.y + centerHeightAboveGround
                    : cam.transform.position.y + centerHeightAboveGround;

                transform.position = pos;
            }
        }

        if (keepStoreDry) RemoveDropsInsideStore();
    }

    // Kills any live drop that has entered the store's roof volume. Because the system simulates
    // in World space, particleBuffer holds world positions, so this is a simple box test. Drops
    // above the roof are untouched, which makes them look like they land on it, and nothing ever
    // reaches the interior. No colliders or extra layers are needed.
    void RemoveDropsInsideStore()
    {
        if (store == null || rainSystem == null) return;

        int count = rainSystem.particleCount;
        if (count <= 0) return;

        if (particleBuffer == null || particleBuffer.Length < count)
            particleBuffer = new ParticleSystem.Particle[Mathf.Max(count, 256)];

        int live = rainSystem.GetParticles(particleBuffer);
        if (live <= 0) return;

        Vector3 origin = store.position;
        float roofY = origin.y + roofHeightAboveStore;
        int kept = 0;

        for (int i = 0; i < live; i++)
        {
            Vector3 p = particleBuffer[i].position;
            bool insideFootprint = Mathf.Abs(p.x - origin.x) <= storeFootprintHalfSize.x &&
                                   Mathf.Abs(p.z - origin.z) <= storeFootprintHalfSize.y;

            if (insideFootprint && p.y <= roofY) continue; // absorbed by the roof, never reaches inside
            particleBuffer[kept++] = particleBuffer[i];
        }

        if (kept != live) rainSystem.SetParticles(particleBuffer, kept);
    }
}
