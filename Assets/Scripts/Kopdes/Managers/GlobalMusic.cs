using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// One continuous music source for MainMenu and MapPlacement. It survives the scene change, so
// the theme never restarts between those two scenes. When MainGameplay loads it fades out and
// hands over to AudioManager, which owns all gameplay music and sound effects from then on.
public class GlobalMusic : MonoBehaviour
{
    public static GlobalMusic Instance { get; private set; }

    [Header("Clips")]
    public AudioClip menuMusic;
    [Tooltip("Optional. Leave empty to keep menuMusic playing unchanged into MapPlacement.")]
    public AudioClip placementMusic;

    [Header("Playback")]
    [Range(0f, 1f)] public float volume = 0.4f;
    public float fadeDuration = 1f;
    public string gameplaySceneName = "MainGameplay";

    AudioSource source;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // only one global music object may exist
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f; // global 2D audio
        source.volume = 0f;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start() => ApplyScene(SceneManager.GetActiveScene().name);

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyScene(scene.name);

    void ApplyScene(string sceneName)
    {
        StopAllCoroutines();

        if (sceneName == gameplaySceneName)
        {
            // AudioManager fades in the gameplay tracks while this one fades away.
            StartCoroutine(FadeOutAndStop());
            return;
        }

        AudioClip clip = sceneName == "MainMenu" ? menuMusic : placementMusic;
        if (clip == null) clip = menuMusic; // a single track keeps both scenes connected
        if (clip == null) return;

        if (source.clip != clip)
        {
            source.clip = clip;
            source.volume = 0f;
            source.Play();
        }
        else if (!source.isPlaying)
        {
            source.Play();
        }

        StartCoroutine(FadeTo(volume, fadeDuration));
    }

    IEnumerator FadeOutAndStop()
    {
        yield return FadeTo(0f, fadeDuration);
        source.Stop();
    }

    IEnumerator FadeTo(float target, float duration)
    {
        float start = source.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            source.volume = Mathf.Lerp(start, target, Mathf.Clamp01(t / duration));
            yield return null;
        }
        source.volume = target;
    }
}
