using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    public enum Mood { Calm, Energetic }

    private struct Resume
    {
        public AudioClip Clip;
        public int Samples;
    }

    [Header("Pieces")]
    [SerializeField] private AudioSource source;

    [Header("Tracks")]
    [SerializeField] private AudioClip[] tracks;
    [SerializeField] private AudioClip[] energeticTracks;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeTime = 1.5f;
    [SerializeField] private float switchFadeTime = 0.8f;

    // A track this close to its end isn't worth resuming.
    private const float EndMarginSeconds = 1f;
    private const float RetryDelay = 0.5f;

    // The player of the scene that was playing before this one.
    private static MusicPlayer current;

    // Where each scene's music was when it was left, so coming back continues from there.
    private static readonly Dictionary<string, Resume> resumes = new Dictionary<string, Resume>();

    private AudioClip[] playlist;
    private int[] order;
    private int orderIndex;
    private int lastTrack = -1;

    private float fade;
    private float fadeTarget = 1f;
    private float fadeDuration;
    private bool leaving;

    // Tracks is the calm list, so every scene that only has it keeps working as before.
    private Mood mood = Mood.Calm;
    private Mood requestedMood = Mood.Calm;
    private bool switching;

    private string sceneName = "";
    private int lastSamples;
    private float retryTimer;
    private bool canResume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        current = null;
        resumes.Clear();
    }

    private void OnValidate()
    {
        fadeTime = Mathf.Max(0.01f, fadeTime);
        switchFadeTime = Mathf.Max(0.01f, switchFadeTime);
        if (source == null) source = GetComponent<AudioSource>();
    }

    private void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();

        // Loop has to stay off, or a track never ends and the next one never comes.
        source.loop = false;
        source.playOnAwake = false;
        source.volume = 0f;
    }

    private void Start()
    {
        sceneName = SceneManager.GetActiveScene().name;
        BuildPlaylist();
        canResume = true;

        // The old player survives the scene change, so it can fade out while this one fades in.
        MusicPlayer previous = current;
        current = this;

        if (transform.parent != null) transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        fadeDuration = fadeTime;
        if (previous != null && previous != this) previous.Leave(fadeTime);
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }

    // Cuts the music right away, used when the game quits.
    public static void StopAll()
    {
        if (current == null) return;

        Destroy(current.gameObject);
        current = null;
    }

    // Fades to the other list of tracks. Without tracks in that list nothing changes.
    public static void SetMood(Mood newMood)
    {
        if (current != null) current.RequestMood(newMood);
    }

    private void Update()
    {
        // Clamped so a browser hiccup doesn't make the fade jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (source.isPlaying) lastSamples = source.timeSamples;

        if (!Mathf.Approximately(fade, fadeTarget))
        {
            fade = Mathf.MoveTowards(fade, fadeTarget, dt / fadeDuration);
            source.volume = fade;
        }

        if (leaving)
        {
            if (Mathf.Approximately(fade, 0f)) Destroy(gameObject);
            return;
        }

        if (switching)
        {
            // The old list keeps playing until it is quiet, then the new one starts.
            if (!Mathf.Approximately(fade, 0f)) return;
            FinishSwitch();
        }

        if (playlist == null || playlist.Length == 0 || source.isPlaying) return;
        if (source.clip != null && source.clip.loadState == AudioDataLoadState.Loading) return;

        if (ContinueInterrupted(dt)) return;

        if (canResume)
        {
            canResume = false;
            if (TryPlayResume()) return;
        }

        PlayNext();
    }

    // The browser can stop the audio when the page loses focus, like with a login popup.
    // That isn't the end of the track, so it goes on from where it was.
    private bool ContinueInterrupted(float dt)
    {
        AudioClip clip = source.clip;
        if (clip == null || lastSamples <= 0) return false;
        if (lastSamples >= clip.samples - clip.frequency * EndMarginSeconds) return false;

        retryTimer -= dt;
        if (retryTimer > 0f) return true;
        retryTimer = RetryDelay;

        source.Play();
        source.timeSamples = Mathf.Clamp(lastSamples, 0, clip.samples - 1);
        return true;
    }

    private void Leave(float duration)
    {
        RememberPosition();

        leaving = true;
        switching = false;
        fadeTarget = 0f;
        fadeDuration = Mathf.Max(0.01f, duration);
    }

    private string ResumeKey(Mood forMood)
    {
        return sceneName + "/" + forMood;
    }

    // Saves the track and the second it was on, for this scene and this list.
    private void RememberPosition()
    {
        if (source.isPlaying) lastSamples = source.timeSamples;

        string key = ResumeKey(mood);
        resumes.Remove(key);

        AudioClip clip = source.clip;
        if (clip == null || lastSamples <= 0) return;
        if (lastSamples >= clip.samples - clip.frequency * EndMarginSeconds) return;

        resumes[key] = new Resume { Clip = clip, Samples = lastSamples };
    }

    private bool TryPlayResume()
    {
        string key = ResumeKey(mood);
        if (!resumes.TryGetValue(key, out Resume saved)) return false;

        resumes.Remove(key);

        int track = System.Array.IndexOf(playlist, saved.Clip);
        if (track < 0) return false;

        PlayFrom(track, saved.Samples);
        return true;
    }

    private bool HasTracks(Mood target)
    {
        AudioClip[] list = target == Mood.Energetic ? energeticTracks : tracks;
        return list != null && list.Length > 0;
    }

    private void RequestMood(Mood newMood)
    {
        if (leaving || !HasTracks(newMood)) return;

        if (newMood == mood)
        {
            // Asked to go back before the switch finished, so it just comes back up.
            if (switching)
            {
                switching = false;
                fadeTarget = 1f;
                fadeDuration = switchFadeTime;
            }
            return;
        }

        RememberPosition();

        requestedMood = newMood;
        switching = true;
        fadeTarget = 0f;
        fadeDuration = switchFadeTime;
    }

    private void FinishSwitch()
    {
        switching = false;
        mood = requestedMood;

        source.Stop();
        lastSamples = 0;
        BuildPlaylist();

        order = null;
        orderIndex = 0;
        lastTrack = -1;
        canResume = true;

        fadeTarget = 1f;
        fadeDuration = switchFadeTime;
    }

    private void BuildPlaylist()
    {
        AudioClip[] list = mood == Mood.Energetic ? energeticTracks : tracks;

        List<AudioClip> valid = new List<AudioClip>();
        if (list != null)
        {
            foreach (AudioClip clip in list)
            {
                if (clip != null) valid.Add(clip);
            }

            if (valid.Count != list.Length)
            {
                Debug.LogWarning("MusicPlayer: some track entries are empty, skipping them.");
            }
        }

        playlist = valid.ToArray();
    }

    private void PlayNext()
    {
        if (order == null || orderIndex >= order.Length) Shuffle();

        int track = order[orderIndex];
        orderIndex++;
        lastTrack = track;

        source.clip = playlist[track];
        source.Play();
        lastSamples = 0;
    }

    // Plays that track first and from that second, and the rest of the round follows in random order.
    private void PlayFrom(int track, int samples)
    {
        Shuffle();
        Swap(0, System.Array.IndexOf(order, track));
        orderIndex = 1;
        lastTrack = track;

        source.clip = playlist[track];
        source.Play();

        int start = Mathf.Clamp(samples, 0, source.clip.samples - 1);
        source.timeSamples = start;
        lastSamples = start;
    }

    // Every track plays once per round, in a new random order each time.
    private void Shuffle()
    {
        int count = playlist.Length;
        order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i;

        for (int i = count - 1; i > 0; i--)
        {
            Swap(i, Random.Range(0, i + 1));
        }

        // The last track of the previous round doesn't open the next one.
        if (count > 1 && order[0] == lastTrack)
        {
            Swap(0, Random.Range(1, count));
        }

        orderIndex = 0;
    }

    private void Swap(int a, int b)
    {
        int temp = order[a];
        order[a] = order[b];
        order[b] = temp;
    }
}