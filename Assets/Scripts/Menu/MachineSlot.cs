using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class MachineSlot : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Image targetImage;

    [Header("Playback Settings")]
    [SerializeField, Min(0.01f)] private float frameTime = 0.1f;

    private enum Mode { Still, Spinning, Settling }

    private MachineData data;
    private Mode mode = Mode.Still;
    private int currentFrame;
    private float timer;
    private System.Action onSettled;

    public RectTransform Rect => (RectTransform)transform;

    public Image Image
    {
        get
        {
            if (targetImage == null) targetImage = GetComponent<Image>();
            return targetImage;
        }
    }

    private bool HasFrames => data != null && data.Frames != null && data.Frames.Length > 0;

    private void OnValidate()
    {
        if (targetImage == null) targetImage = GetComponent<Image>();
    }

    private void Update()
    {
        if (mode == Mode.Still || !HasFrames) return;

        timer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (timer < frameTime) return;

        timer -= frameTime;
        currentFrame++;

        if (mode == Mode.Settling && currentFrame >= data.Frames.Length)
        {
            Settle();
            return;
        }

        currentFrame %= data.Frames.Length;
        ShowFrame();
    }

    public void Setup(MachineData machine)
    {
        data = machine;
        mode = Mode.Still;
        onSettled = null;
        timer = 0f;
        currentFrame = 0;
        ShowFront();
    }

    public void StartSpin()
    {
        onSettled = null;
        timer = 0f;
        currentFrame = 0;
        mode = Mode.Spinning;
        ShowFrame();
    }

    public void SettleToFront(System.Action onFinished = null)
    {
        onSettled = onFinished;

        if (!HasFrames)
        {
            Settle();
            return;
        }

        mode = Mode.Settling;
    }

    private void Settle()
    {
        mode = Mode.Still;
        currentFrame = 0;
        ShowFront();

        System.Action callback = onSettled;
        onSettled = null;
        if (callback != null) callback();
    }

    private void ShowFront()
    {
        if (data != null && data.FrontFrame != null)
        {
            Image.sprite = data.FrontFrame;
            return;
        }

        ShowFrame();
    }

    private void ShowFrame()
    {
        if (!HasFrames) return;

        Sprite sprite = data.Frames[currentFrame];
        if (sprite != null) Image.sprite = sprite;
    }
}