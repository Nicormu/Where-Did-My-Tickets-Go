using System.Collections.Generic;
using UnityEngine;

public class GhostFade
{
    private readonly GameObject root;
    private readonly SpriteRenderer[] renderers;
    private readonly float[] baseAlpha;

    private float alpha;
    private float target;

    public float Alpha => alpha;
    public bool IsGone => alpha <= 0f && target <= 0f;

    public GhostFade(GameObject ghost)
    {
        root = ghost;
        renderers = ghost != null ? ghost.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
        baseAlpha = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            float a = renderers[i].color.a;
            baseAlpha[i] = a > 0.01f ? a : 0.6f;
        }
    }

    public void AddTo(List<SpriteRenderer> list)
    {
        list.AddRange(renderers);
    }

    public void Show()
    {
        target = 1f;
        if (root != null) root.SetActive(true);
    }

    public void Hide()
    {
        target = 0f;
    }

    public void HideNow()
    {
        alpha = 0f;
        target = 0f;
        if (root != null) root.SetActive(false);
    }

    public void Step(float dt, float fadeTime)
    {
        alpha = Mathf.MoveTowards(alpha, target, dt / fadeTime);
        if (IsGone && root != null) root.SetActive(false);
    }

    public void Apply(Transform ball, float ballAlpha)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            float value = baseAlpha[i] * alpha;
            if (ball != null && renderers[i].transform.IsChildOf(ball)) value *= ballAlpha;

            Color color = renderers[i].color;
            color.a = value;
            renderers[i].color = color;
        }
    }
}