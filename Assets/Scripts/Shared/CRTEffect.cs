using UnityEngine;
using UnityEngine.UI;

public class CRTEffect : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Image windowImage;
    [SerializeField] private RectTransform content;
    [SerializeField] private Image screenBackground;
    [SerializeField] private CanvasGroup gameBackgroundGroup;
    [SerializeField] private RawImage noise;
    [SerializeField] private CanvasGroup titleGroup;
    [SerializeField] private Image flash;
    [SerializeField] private GameObject blackCover;

    [Header("Start state")]
    [SerializeField] private bool startsBlack = true;

    [Header("Turn on timing (seconds)")]
    [SerializeField] private float lineTime = 0.6f;
    [SerializeField] private float openTime = 0.8f;
    [SerializeField] private float staticTime = 3f;
    [SerializeField] private float flashTime = 0.6f;
    [SerializeField] private float titleHoldTime = 2f;

    [Header("Turn off")]
    [SerializeField] private float turnOffDuration = 1.2f;
    [SerializeField] private float turnOffFadeTime = 0.4f;

    [Header("Look")]
    [SerializeField] private float lineThickness = 6f;
    [SerializeField] private Texture2D noiseTexture;
    [SerializeField] private Vector2 noiseTiling = new Vector2(4f, 2.25f);
    [SerializeField] private float noiseStepTime = 0.05f;
    [SerializeField] private float staticFlicker = 0.08f;

    [Header("Audio")]
    [SerializeField] private AudioSource staticSource;
    [SerializeField] private AudioSource popSource;
    [SerializeField, Range(0f, 1f)] private float staticVolume = 0.6f;

    private float position;
    private float endPosition;
    private float speed;
    private bool isPlaying;
    private bool turningOn;
    private System.Action onComplete;

    private float fade = 1f;
    private float fadeDuration;

    private float noiseTimer;
    private float flicker;
    private Texture2D generatedNoise;

    public bool IsPlaying => isPlaying;

    private float LineEnd => lineTime;
    private float OpenEnd => lineTime + openTime;
    private float StaticEnd => OpenEnd + staticTime;
    private float FlashEnd => StaticEnd + flashTime;
    private float TotalTime => FlashEnd + titleHoldTime;

    private void OnValidate()
    {
        lineTime = Mathf.Max(0.01f, lineTime);
        openTime = Mathf.Max(0.01f, openTime);
        staticTime = Mathf.Max(0.01f, staticTime);
        flashTime = Mathf.Max(0.01f, flashTime);
        titleHoldTime = Mathf.Max(0f, titleHoldTime);
        turnOffDuration = Mathf.Max(0.01f, turnOffDuration);
        turnOffFadeTime = Mathf.Max(0f, turnOffFadeTime);
        noiseStepTime = Mathf.Max(0.01f, noiseStepTime);
    }

    private void Awake()
    {
        PrepareBlackCover();

        if (noiseTexture == null)
        {
            generatedNoise = BuildNoiseTexture();
            noise.texture = generatedNoise;
        }
        else
        {
            noise.texture = noiseTexture;
        }

        if (blackCover != null) blackCover.SetActive(startsBlack);
        JitterNoise();
        ApplyAt(0f);
    }

    private void OnDestroy()
    {
        if (generatedNoise != null) Destroy(generatedNoise);
    }

    // Makes sure the black cover fills the whole screen and sits behind everything else.
    private void PrepareBlackCover()
    {
        if (blackCover == null) return;

        RectTransform rect = blackCover.GetComponent<RectTransform>();
        if (rect == null) return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.SetAsFirstSibling();
    }

    public void PlayTurnOn(System.Action onFinished = null)
    {
        Begin(0f, TotalTime, 1f, true, 0f, onFinished);
    }

    public void PlayTurnOff(System.Action onFinished = null)
    {
        // Same effect backwards, starting from the static phase.
        Begin(StaticEnd, 0f, -(StaticEnd / turnOffDuration), false, turnOffFadeTime, onFinished);
    }

    private void Begin(float from, float to, float playSpeed, bool isTurnOn, float fadeTime, System.Action onFinished)
    {
        // This object can stay disabled in the scene while working, so it wakes up here.
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        position = from;
        endPosition = to;
        speed = playSpeed;
        turningOn = isTurnOn;
        onComplete = onFinished;
        isPlaying = true;
        noiseTimer = 0f;

        // The screen fades in over what was there. The black cover waits until that's done.
        fadeDuration = fadeTime;
        fade = fadeTime > 0f ? 0f : 1f;
        if (blackCover != null && fade >= 1f) blackCover.SetActive(true);

        ApplyAt(position);

        if (staticSource != null && staticSource.clip != null) staticSource.Play();
        if (isTurnOn && popSource != null && popSource.clip != null) popSource.Play();
    }

    private void Update()
    {
        if (!isPlaying) return;

        // Clamped so a browser hiccup doesn't make the animation jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        bool fading = fade < 1f;
        if (fading)
        {
            fade = Mathf.MoveTowards(fade, 1f, dt / fadeDuration);
            if (fade >= 1f && blackCover != null) blackCover.SetActive(true);
        }
        else
        {
            position += speed * dt;
        }

        bool finished = !fading && (speed > 0f ? position >= endPosition : position <= endPosition);
        if (finished) position = endPosition;

        noiseTimer += dt;
        if (noiseTimer >= noiseStepTime)
        {
            noiseTimer = 0f;
            JitterNoise();
        }

        ApplyAt(position);

        if (finished) Finish();
    }

    private void Finish()
    {
        isPlaying = false;

        if (staticSource != null) staticSource.Stop();
        if (!turningOn && popSource != null && popSource.clip != null) popSource.Play();

        System.Action callback = onComplete;
        onComplete = null;
        if (callback != null) callback();
    }

    private void JitterNoise()
    {
        noise.uvRect = new Rect(Random.value, Random.value, noiseTiling.x, noiseTiling.y);
        flicker = Random.value * staticFlicker;
    }

    private void ApplyAt(float p)
    {
        Vector2 full = ((RectTransform)transform).rect.size;
        content.sizeDelta = full;

        float windowWidth = 0f;
        float windowHeight = lineThickness;
        float windowAlpha = 0f;
        float backgroundAlpha = 0f;
        float gameBackgroundAlpha = 0f;
        float noiseAlpha = 0f;
        float flashAlpha = 0f;
        float titleAlpha = 0f;

        if (p <= 0f)
        {
            // Screen is off.
        }
        else if (p < LineEnd)
        {
            // A thin white line grows sideways.
            float u = p / lineTime;
            windowWidth = Mathf.Lerp(lineThickness, full.x, u * u);
            windowAlpha = Mathf.Clamp01(u * 8f);
        }
        else if (p < OpenEnd)
        {
            // The line opens up into the full screen.
            float u = (p - LineEnd) / openTime;
            windowWidth = full.x;
            windowHeight = Mathf.Lerp(lineThickness, full.y, 1f - (1f - u) * (1f - u));
            windowAlpha = 1f;
            backgroundAlpha = u;
            noiseAlpha = u;
        }
        else if (p < StaticEnd)
        {
            // White noise that slowly calms down.
            float u = (p - OpenEnd) / staticTime;
            windowWidth = full.x;
            windowHeight = full.y;
            windowAlpha = 1f;
            backgroundAlpha = 1f;
            noiseAlpha = Mathf.Lerp(1f, 0.25f, u);
            flashAlpha = flicker;
        }
        else if (p < FlashEnd)
        {
            // Flash, and the title shows up right after the peak.
            float u = (p - StaticEnd) / flashTime;
            windowWidth = full.x;
            windowHeight = full.y;
            windowAlpha = 1f;
            backgroundAlpha = 1f;
            noiseAlpha = Mathf.Lerp(0.25f, 0f, u);
            flashAlpha = 1f - Mathf.Abs(2f * u - 1f);
            float postFlash = Mathf.Clamp01((u - 0.5f) * 2f);
            gameBackgroundAlpha = postFlash;
            titleAlpha = postFlash;
        }
        else
        {
            // Title holds on screen.
            windowWidth = full.x;
            windowHeight = full.y;
            windowAlpha = 1f;
            backgroundAlpha = 1f;
            gameBackgroundAlpha = 1f;
            titleAlpha = 1f;
        }

        // Soft start of the turn off: the whole screen fades in.
        windowAlpha *= fade;
        backgroundAlpha *= fade;
        noiseAlpha *= fade;
        flashAlpha *= fade;

        bool windowVisible = windowAlpha > 0f;
        if (windowImage.gameObject.activeSelf != windowVisible)
        {
            windowImage.gameObject.SetActive(windowVisible);
        }

        if (windowVisible)
        {
            windowImage.rectTransform.sizeDelta = new Vector2(windowWidth, windowHeight);
            SetAlpha(windowImage, windowAlpha);
            SetAlpha(screenBackground, backgroundAlpha);
            SetAlpha(noise, noiseAlpha);
            SetAlpha(flash, flashAlpha);
            gameBackgroundGroup.alpha = gameBackgroundAlpha;
            titleGroup.alpha = titleAlpha;
        }

        if (staticSource != null) staticSource.volume = noiseAlpha * staticVolume;
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }

    // Placeholder noise, used only when no noiseTexture is assigned.
    private static Texture2D BuildNoiseTexture()
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Point;

        Color32[] pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            byte v = (byte)Random.Range(0, 256);
            pixels[i] = new Color32(v, v, v, 255);
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}