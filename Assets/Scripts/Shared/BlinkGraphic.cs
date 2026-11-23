using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class BlinkGraphic : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Graphic targetGraphic;
    [SerializeField] private Selectable parentSelectable;

    [Header("Timing (seconds)")]
    [SerializeField] private float cycleTime = 0.8f;
    [SerializeField] private bool hardBlink = true;

    [Header("Look")]
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 1f;
    [SerializeField] private bool onlyWhenSelected = false;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private bool playOnEnable = false;

    private float timer;
    private int lastCycleIndex;

    private void OnValidate()
    {
        cycleTime = Mathf.Max(0.05f, cycleTime);
        if (targetGraphic == null) targetGraphic = GetComponent<Graphic>();
        if (parentSelectable == null) parentSelectable = GetComponentInParent<Selectable>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        timer = 0f;
        lastCycleIndex = 0;
        ApplyAlpha(maxAlpha);

        if (playOnEnable && (!onlyWhenSelected || IsSelected()))
        {
            PlayBeep();
        }
    }

    private void OnDisable()
    {
        ApplyAlpha(maxAlpha);
    }

    private void Update()
    {
        if (targetGraphic == null) return;

        if (onlyWhenSelected && !IsSelected())
        {
            timer = 0f;
            lastCycleIndex = 0;
            ApplyAlpha(maxAlpha);
            return;
        }

        timer += Time.unscaledDeltaTime;

        int currentCycle = Mathf.FloorToInt(timer / cycleTime);
        if (currentCycle > lastCycleIndex)
        {
            lastCycleIndex = currentCycle;
            PlayBeep();
        }

        float u = (timer % cycleTime) / cycleTime;

        float t = hardBlink
            ? (u < 0.5f ? 1f : 0f)
            : 0.5f + 0.5f * Mathf.Cos(u * Mathf.PI * 2f);

        ApplyAlpha(Mathf.Lerp(minAlpha, maxAlpha, t));
    }

    private void PlayBeep()
    {
        if (audioSource != null && audioSource.clip != null)
        {
            audioSource.PlayOneShot(audioSource.clip);
        }
    }

    private bool IsSelected()
    {
        if (parentSelectable == null || EventSystem.current == null) return false;
        return EventSystem.current.currentSelectedGameObject == parentSelectable.gameObject;
    }

    private void ApplyAlpha(float alpha)
    {
        if (targetGraphic == null) return;
        Color c = targetGraphic.color;
        c.a = alpha;
        targetGraphic.color = c;
    }
}