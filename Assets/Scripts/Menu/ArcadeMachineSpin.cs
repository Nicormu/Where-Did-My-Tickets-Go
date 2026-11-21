using UnityEngine;
using UnityEngine.UI;

public class ArcadeMachineSpin : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Image targetImage;
    [SerializeField] private Sprite[] frames = new Sprite[8];

    [Header("Timing (seconds)")]
    [SerializeField, Range(0.2f, 0.3f)] private float frameTime = 0.25f;

    private int frameIndex;
    private float timer;

    private void OnValidate()
    {
        if (targetImage == null) targetImage = GetComponent<Image>();
    }

    private void Awake()
    {
        if (targetImage == null) targetImage = GetComponent<Image>();
    }

    private void OnEnable()
    {
        timer = 0f;
        ShowFrame();
    }

    private void Update()
    {
        if (targetImage == null || frames == null || frames.Length == 0) return;

        // Clamped so a browser hiccup doesn't make the machine skip frames.
        // The cap (0.1) is lower than the shortest Frame Time (0.2), so one step per frame is enough.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        timer += dt;
        if (timer < frameTime) return;

        timer -= frameTime;
        frameIndex = (frameIndex + 1) % frames.Length;
        ShowFrame();
    }

    private void ShowFrame()
    {
        if (targetImage == null || frames == null || frames.Length == 0) return;

        Sprite frame = frames[frameIndex];
        if (frame != null) targetImage.sprite = frame;
    }
}