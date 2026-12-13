using System;
using UnityEngine;
using UnityEngine.UI;

// The key drawing of a ghost hint, with its own sprites for PC and phone.
[Serializable]
public class GhostKey
{
    [SerializeField] private Image image;
    [SerializeField] private Sprite pcUp;
    [SerializeField] private Sprite pcDown;
    [SerializeField] private Sprite mobileUp;
    [SerializeField] private Sprite mobileDown;

    private float baseAlpha = -1f;

    public void SetAlpha(float alpha)
    {
        if (image == null) return;
        if (baseAlpha < 0f) baseAlpha = image.color.a;

        Color color = image.color;
        color.a = baseAlpha * alpha;
        image.color = color;
    }

    public void SetVisible(bool visible)
    {
        if (image != null) image.gameObject.SetActive(visible);
    }

    public void SetPressed(bool pressed)
    {
        if (image == null) return;

        bool mobile = DeviceSpriteSwitcher.IsMobile;
        Sprite sprite = mobile
            ? (pressed ? mobileDown : mobileUp)
            : (pressed ? pcDown : pcUp);

        if (sprite != null) image.sprite = sprite;
    }
}