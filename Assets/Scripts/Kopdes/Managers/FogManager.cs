using UnityEngine;

// Drives Unity's global fog from the day's rolled weather. Each rain tier has its own profile,
// and the script blends smoothly between neighbouring tiers so a storm does not snap on.
// DayManager.CurrentWeatherEvent is used instead of name matching, so renaming an event asset
// cannot break the mapping.
public class FogManager : MonoBehaviour
{
    [System.Serializable]
    public class FogProfile
    {
        public Color color;
        public float density;
        public float start;
        public float end;
    }

    public DayManager dayManager;

    [Header("Fog mode")]
    public FogMode fogMode = FogMode.ExponentialSquared; // Exponential modes use Density; Linear uses Start/End

    [Header("Clear day - brighter, thin haze")]
    public FogProfile clear = new FogProfile { color = new Color(0.88f, 0.93f, 1f), density = 0.0015f, start = 70f, end = 320f };

    [Header("Light Rain")]
    public FogProfile lightRain = new FogProfile { color = new Color(0.68f, 0.73f, 0.79f), density = 0.008f, start = 28f, end = 170f };

    [Header("Rain")]
    public FogProfile rain = new FogProfile { color = new Color(0.52f, 0.57f, 0.63f), density = 0.016f, start = 14f, end = 115f };

    [Header("Heavy Rain")]
    public FogProfile heavyRain = new FogProfile { color = new Color(0.38f, 0.42f, 0.48f), density = 0.028f, start = 7f, end = 75f };

    [Header("Storming")]
    public FogProfile storm = new FogProfile { color = new Color(0.22f, 0.24f, 0.29f), density = 0.045f, start = 3f, end = 45f };

    [Tooltip("Fog tiers crossed per second. 1.2 = about 0.8s per tier; clear to storm takes ~3.3s.")]
    public float transitionSpeed = 1.2f;

    // 0 = clear, 1 = light rain, 2 = rain, 3 = heavy rain, 4 = storming.
    float severity;

    void OnEnable()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = fogMode;
        severity = TargetSeverity();
        Apply(severity);
    }

    void Update()
    {
        if (dayManager == null) return;

        severity = Mathf.MoveTowards(severity, TargetSeverity(), transitionSpeed * Time.deltaTime);
        Apply(severity);
    }

    float TargetSeverity()
    {
        WeatherEventData ev = dayManager != null ? dayManager.CurrentWeatherEvent : null;
        if (ev == null || !ev.isRainType) return 0f;
        return 1f + (int)ev.rainFogTier; // enum values 0-3 -> severities 1-4
    }

    FogProfile Get(int i)
    {
        FogProfile p = i switch
        {
            0 => clear,
            1 => lightRain,
            2 => rain,
            3 => heavyRain,
            _ => storm
        };
        return p ?? clear ?? new FogProfile { color = Color.white, density = 0.005f };
    }

    // Interpolates between the two neighbouring profiles so intermediate severity values
    // (during a transition) produce intermediate fog rather than snapping between presets.
    FogProfile Sample(float s)
    {
        int i = Mathf.Clamp(Mathf.FloorToInt(s), 0, 4);
        int j = Mathf.Min(i + 1, 4);
        float t = s - i;
        FogProfile a = Get(i);
        FogProfile b = Get(j);

        return new FogProfile
        {
            color = Color.Lerp(a.color, b.color, t),
            density = Mathf.Lerp(a.density, b.density, t),
            start = Mathf.Lerp(a.start, b.start, t),
            end = Mathf.Lerp(a.end, b.end, t)
        };
    }

    void Apply(float s)
    {
        FogProfile p = Sample(s);
        RenderSettings.fogColor = p.color;
        RenderSettings.fogDensity = p.density;
        RenderSettings.fogStartDistance = p.start;
        RenderSettings.fogEndDistance = p.end;
    }

    void OnDisable()
    {
        RenderSettings.fog = false;
    }
}
