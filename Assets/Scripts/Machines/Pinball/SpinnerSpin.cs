using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SpinnerSpin : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private SpriteRenderer targetRenderer;

    [Header("Sprites")]
    [SerializeField] private Sprite[] spinFrames;
    [SerializeField] private Sprite[] sides;

    [Header("Timing (seconds)")]
    [SerializeField] private float frameTime = 0.05f;
    [SerializeField] private float minSpinTime = 0.6f;
    [SerializeField] private float maxSpinTime = 1.2f;

    [Header("Audio")]
    [SerializeField] private AudioClip spinClip;
    private AudioSource audioSource;

    private bool spinning;
    private float spinTimer;
    private float frameTimer;
    private int currentFrame;

    private void OnValidate()
    {
        frameTime = Mathf.Max(0.01f, frameTime);
        minSpinTime = Mathf.Max(0.05f, minSpinTime);
        maxSpinTime = Mathf.Max(minSpinTime, maxSpinTime);
        if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    private void Awake()
    {
        if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        ShowSprite(sides != null && sides.Length > 0 ? sides[0] : null);
    }

    private void OnDisable()
    {
        spinning = false;
        if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
    }

    private void Update()
    {
        if (!spinning) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        spinTimer -= dt;
        frameTimer += dt;

        while (frameTimer >= frameTime)
        {
            frameTimer -= frameTime;
            currentFrame = (currentFrame + 1) % spinFrames.Length;
            ShowSprite(spinFrames[currentFrame]);
        }

        if (spinTimer <= 0f) Land();
    }

    public void Spin()
    {
        if (spinFrames == null || spinFrames.Length == 0)
        {
            Land();
            return;
        }

        spinning = true;
        spinTimer = Random.Range(minSpinTime, maxSpinTime);

        if (audioSource != null && spinClip != null)
        {
            audioSource.clip = spinClip;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    private void Land()
    {
        spinning = false;
        frameTimer = 0f;

        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        if (sides == null || sides.Length == 0) return;
        ShowSprite(sides[Random.Range(0, sides.Length)]);
    }

    private void ShowSprite(Sprite sprite)
    {
        if (targetRenderer != null && sprite != null) targetRenderer.sprite = sprite;
    }
}