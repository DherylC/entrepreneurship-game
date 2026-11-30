using System.Collections;
using UnityEngine;

// One place for all music and sound. Music uses 2D sources (global audio); positional SFX
// spawn a short-lived 3D source at the relevant transform. DayManager, FirstPersonController,
// Thief and NotificationEvents all call into this, so no gameplay script needs to know which
// clip plays when.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Music clips (global 2D)")]
    public AudioClip calm;       // main music option A
    public AudioClip calmHype;   // main music option B - picked 50/50 with calm at day start
    public AudioClip lightRain;  // Light Rain and Rain
    public AudioClip storm;      // Heavy Rain and Storming
    public AudioClip calmNight;  // after closing bell
    public AudioClip actionMusic; // while a thief is present

    [Header("SFX clips")]
    public AudioClip doorRing;      // local, on the door, hours 9-19
    public AudioClip footsteps;     // local, on the guard, only while moving
    public AudioClip thiefAlarm;    // local, on the door, when a thief enters
    public AudioClip closingBell;   // global
    public AudioClip chirpingBirds; // global, at opening
    public AudioClip crowd;         // global, busy hours 12-18
    public AudioClip notification;  // global, on every toast
    public AudioClip catchClip;     // local, at the thief, when caught

    [Header("Volumes")]
    [Range(0f, 1f)] public float mainVolume = 1f;
    [Range(0f, 1f)] public float rainDuckMultiplier = 0.6f; // 40% cut to main music during rain
    [Range(0f, 1f)] public float weatherVolume = 0.55f;
    [Range(0f, 1f)] public float actionVolume = 0.9f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    [Tooltip("How fast music levels cross-fade, in volume units per second.")]
    public float fadeSpeed = 1.5f;
    public float nightMusicDelay = 0.8f;  // lets the closing bell land before night music starts
    public float actionMusicDelay = 0.4f; // lets the thief alarm land before action music starts

    [Header("Scene references")]
    [Tooltip("Set at runtime by GameplaySceneBootstrapper from the store prefab's Door child.")]
    public Transform door;

    AudioSource mainSource, weatherSource, actionSource, globalSfx;
    bool weatherActive, thiefActive, nightActive;

    void Awake()
    {
        Instance = this;
        mainSource = CreateSource("MainMusic", true);
        weatherSource = CreateSource("WeatherMusic", true);
        actionSource = CreateSource("ActionMusic", true);
        globalSfx = CreateSource("GlobalSFX", false);
    }

    AudioSource CreateSource(string name, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f; // global / 2D
        source.volume = 0f;
        return source;
    }

    void OnEnable()
    {
        NotificationEvents.OnNotify += HandleNotification;
    }

    void OnDisable()
    {
        NotificationEvents.OnNotify -= HandleNotification;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        // Rain ducks the main track by 40%. A thief replaces the main track entirely; when the
        // thief is gone the previous main (and its rain ducking, if any) fades back in naturally.
        float duck = weatherActive ? rainDuckMultiplier : 1f;
        float mainTarget = nightActive ? mainVolume : (thiefActive ? 0f : mainVolume * duck);
        float weatherTarget = (weatherActive && !thiefActive && !nightActive) ? weatherVolume : 0f;
        float actionTarget = thiefActive ? actionVolume : 0f;

        mainSource.volume = Mathf.MoveTowards(mainSource.volume, mainTarget, fadeSpeed * Time.deltaTime);
        weatherSource.volume = Mathf.MoveTowards(weatherSource.volume, weatherTarget, fadeSpeed * Time.deltaTime);
        actionSource.volume = Mathf.MoveTowards(actionSource.volume, actionTarget, fadeSpeed * Time.deltaTime);
    }

    // Called from DayManager.BeginDay() after the weather roll, so the correct layer is ready
    // from the moment the store opens.
    public void StartDay(WeatherEventData weather)
    {
        // Cancel any pending night/action transition so a fast day advance cannot switch the
        // music to calmNight in the middle of the new day.
        StopAllCoroutines();

        nightActive = false;
        thiefActive = false;
        weatherActive = weather != null && weather.isRainType;

        weatherSource.Stop();
        actionSource.Stop();

        AudioClip pick = Random.value < 0.5f ? calm : calmHype;
        if (pick != null)
        {
            mainSource.clip = pick;
            mainSource.Play();
        }

        if (weatherActive)
        {
            bool heavy = weather.rainFogTier >= WeatherEventData.RainFogTier.HeavyRain;
            weatherSource.clip = heavy ? storm : lightRain;
            if (weatherSource.clip != null) weatherSource.Play();
        }

        PlayGlobal(chirpingBirds, sfxVolume);
    }

    // Called on every regular hour tick. Door ring is local to the door; crowd is global.
    public void OnHourTick(int hour)
    {
        if (hour >= 9 && hour <= 19) PlayAt(doorRing, door, sfxVolume);
        if (hour >= 12 && hour <= 18) PlayGlobal(crowd, sfxVolume * 0.6f);
    }

    // Called on the closing tick: bell first, then the night track once the bell has landed.
    public void PlayClosing()
    {
        PlayGlobal(closingBell, sfxVolume);
        StartCoroutine(StartNightAfter(nightMusicDelay));
    }

    IEnumerator StartNightAfter(float delay)
    {
        yield return new WaitForSeconds(delay);

        nightActive = true;
        weatherActive = false;
        thiefActive = false;
        actionSource.Stop();
        weatherSource.Stop();

        if (calmNight != null)
        {
            mainSource.clip = calmNight;
            mainSource.Play();
        }
    }

    // Called the moment a thief spawns. The alarm rings at the door, then action music takes
    // over from the main track (and from the rain layer).
    public void StartTheft()
    {
        PlayAt(thiefAlarm, door, sfxVolume);
        thiefActive = true;
        StartCoroutine(StartActionAfter(actionMusicDelay));
    }

    IEnumerator StartActionAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (!thiefActive || actionMusic == null) yield break;
        actionSource.clip = actionMusic;
        actionSource.Play();
    }

    // Called by DayManager.NotifyTheftResult for both caught and escaped thieves.
    public void EndTheft(bool caught)
    {
        thiefActive = false;
        actionSource.Stop();
    }

    public void PlayCatch(Transform thief) => PlayAt(catchClip, thief, sfxVolume);

    public void PlayFootstep(Transform guard) => PlayAt(footsteps, guard, sfxVolume * 0.5f);

    void HandleNotification(string message) => PlayGlobal(notification, sfxVolume);

    public void PlayGlobal(AudioClip clip, float volume = 1f)
    {
        if (clip == null || globalSfx == null) return;
        globalSfx.PlayOneShot(clip, volume);
    }

    // Spawns a temporary 3D source at the given object so the sound belongs to that position.
    public void PlayAt(AudioClip clip, Transform at, float volume = 1f)
    {
        if (clip == null || at == null) return;

        var go = new GameObject("OneShotAudio");
        go.transform.position = at.position;
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.spatialBlend = 1f;
        source.volume = volume;
        source.Play();
        Destroy(go, clip.length + 0.1f);
    }
}
