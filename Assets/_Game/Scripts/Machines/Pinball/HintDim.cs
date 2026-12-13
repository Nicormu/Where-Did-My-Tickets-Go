using System.Collections.Generic;
using UnityEngine;

// Darkens the table while a hint is up and draws the important sprites above the shade.
public class HintDim : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private SpriteRenderer shade;

    [Header("Look")]
    [SerializeField, Range(0f, 1f)] private float darkness = 0.6f;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeTime = 0.25f;

    private const int OrderOffset = 100;

    private readonly List<SpriteRenderer> lifted = new List<SpriteRenderer>();
    private readonly List<int> layers = new List<int>();
    private readonly List<int> orders = new List<int>();

    private Object owner;
    private float alpha;
    private float target;

    private void OnValidate()
    {
        fadeTime = Mathf.Max(0.01f, fadeTime);
        if (shade == null) shade = GetComponent<SpriteRenderer>();
    }

    private void Awake()
    {
        if (shade == null) shade = GetComponent<SpriteRenderer>();
        Apply();
    }

    private void OnDisable()
    {
        alpha = 0f;
        target = 0f;
        Restore();
        Apply();
    }

    private void Update()
    {
        if (Mathf.Approximately(alpha, target)) return;

        // Clamped so a browser hiccup doesn't make the fade jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        alpha = Mathf.MoveTowards(alpha, target, dt / fadeTime);
        Apply();

        // The sprites go back to their place once the shade is gone.
        if (alpha <= 0f) Restore();
    }

    public void Show(Object who, List<SpriteRenderer> highlight)
    {
        Restore();
        owner = who;
        target = 1f;

        foreach (SpriteRenderer item in highlight)
        {
            if (item == null || lifted.Contains(item)) continue;

            lifted.Add(item);
            layers.Add(item.sortingLayerID);
            orders.Add(item.sortingOrder);

            item.sortingLayerID = shade.sortingLayerID;
            item.sortingOrder = shade.sortingOrder + OrderOffset + item.sortingOrder;
        }
    }

    public void Hide(Object who)
    {
        if (owner == who) target = 0f;
    }

    private void Apply()
    {
        if (shade == null) return;

        Color color = shade.color;
        color.a = darkness * alpha;
        shade.color = color;
        shade.enabled = alpha > 0f;
    }

    private void Restore()
    {
        for (int i = 0; i < lifted.Count; i++)
        {
            if (lifted[i] == null) continue;

            lifted[i].sortingLayerID = layers[i];
            lifted[i].sortingOrder = orders[i];
        }

        lifted.Clear();
        layers.Clear();
        orders.Clear();
    }
}