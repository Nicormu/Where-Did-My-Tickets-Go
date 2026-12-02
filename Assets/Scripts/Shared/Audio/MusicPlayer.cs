using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    public enum Mood { Calm, Energetic }

    [Header("Pieces")]
    [SerializeField] private AudioSource source;

    [Header("Tracks")]
    [SerializeField] private AudioClip[] tracks;
    [SerializeField] private AudioClip[] energeticTracks;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeTime = 1.5f;
    [SerializeField] private float switchFadeTime = 0.8f;

    // The player of the scene that was playing before this one.
    private static MusicPlayer current;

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
        BuildPlaylist();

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

        PlayNext();
    }

    private void Leave(float duration)
    {
        leaving = true;
        switching = false;
        fadeTarget = 0f;
        fadeDuration = Mathf.Max(0.01f, duration);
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
        BuildPlaylist();

        order = null;
        orderIndex = 0;
        lastTrack = -1;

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