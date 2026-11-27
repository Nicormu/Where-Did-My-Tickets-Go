using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class UISpriteAnimator : MonoBehaviour
{
    [System.Serializable]
    private class FrameSet
    {
        [SerializeField] private Sprite[] frames;

        public Sprite[] Frames => frames;
        public bool IsValid => frames != null && frames.Length > 0;
    }

    [Header("Target & Frames")]
    [SerializeField] private Image targetImage;
    [SerializeField] private Sprite[] frames;

    [Header("Pool (optional)")]
    [SerializeField] private FrameSet[] pool;
    [SerializeField] private bool randomizeOnEnable = true;

    [Header("Playback Settings")]
    [SerializeField, Min(0.01f)] private float frameTime = 0.1f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool useUnscaledTime = true;

    private int currentFrame;
    private float timer;
    private bool isPlaying;
    private int lastSetIndex = -1;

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
        if (randomizeOnEnable) PickFromPool();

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

    // Picks a random set from the pool, never the same one twice in a row.
    private void PickFromPool()
    {
        if (pool == null || pool.Length == 0) return;

        List<int> valid = new List<int>();
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null && pool[i].IsValid) valid.Add(i);
        }

        if (valid.Count == 0) return;

        if (valid.Count > 1) valid.Remove(lastSetIndex);

        lastSetIndex = valid[Random.Range(0, valid.Count)];
        frames = pool[lastSetIndex].Frames;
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