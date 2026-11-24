using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SfxPlayer : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private AudioSource source;

    private static SfxPlayer instance;

    private void OnValidate()
    {
        if (source == null) source = GetComponent<AudioSource>();
    }

    private void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // Sounds can overlap, so quick ones don't cut each other off.
    public static void Play(AudioClip clip)
    {
        if (clip == null || instance == null) return;

        instance.source.PlayOneShot(clip);
    }
}