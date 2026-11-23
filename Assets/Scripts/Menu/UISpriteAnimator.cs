using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class UISpriteAnimator : MonoBehaviour
{
    [Header("Target & Frames")]
    [SerializeField] private Image targetImage;
    [SerializeField] private Sprite[] frames;

    [Header("Playback Settings")]
    [SerializeField, Min(0.01f)] private float frameTime = 0.1f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool useUnscaledTime = true;

    private int currentFrame;
    private float timer;
    private bool isPlaying;

    private void OnValidate()
    {
        if (targetImage == null)
            targetImage = GetComponent<Image>();
    }

    private void Awake()
    {
        if (targetImage == null)
            targetImage = GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (playOnEnable)
        {
            Play(reset: true);
        }
    }

    private void Update()
    {
        if (!isPlaying || targetImage == null || frames == null || frames.Length == 0)
            return;

        float rawDt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float dt = Mathf.Min(rawDt, frameTime); 

        timer += dt;
        if (timer < frameTime) return;

        timer -= frameTime;
        AdvanceFrame();
    }

    private void AdvanceFrame()
    {
        currentFrame++;

        if (currentFrame >= frames.Length)
        {
            if (loop)
            {
                currentFrame = 0;
            }
            else
            {
                currentFrame = frames.Length - 1;
                isPlaying = false;
                return;
            }
        }

        ShowFrame();
    }

    private void ShowFrame()
    {
        if (targetImage == null || frames == null || frames.Length == 0) return;

        Sprite sprite = frames[currentFrame];
        if (sprite != null)
        {
            targetImage.sprite = sprite;
        }
    }


    public void Play(bool reset = false)
    {
        if (reset)
        {
            currentFrame = 0;
            timer = 0f;
            ShowFrame();
        }
        isPlaying = true;
    }

    public void Pause()
    {
        isPlaying = false;
    }

    public void Stop()
    {
        isPlaying = false;
        currentFrame = 0;
        timer = 0f;
        ShowFrame();
    }

    public void SetFrames(Sprite[] newFrames, bool autoPlay = true)
    {
        frames = newFrames;
        if (autoPlay) Play(reset: true);
    }
}