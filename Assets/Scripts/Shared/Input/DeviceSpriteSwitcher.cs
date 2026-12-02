using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DeviceSpriteSwitcher : MonoBehaviour
{
    [System.Serializable]
    private struct PlatformImage
    {
        public Image targetImage;
        public Sprite pcSprite;
        public Sprite mobileSprite;
    }

    [Header("Platform")]
    [SerializeField] private bool forceMobileInEditor;

    [Header("Images")]
    [SerializeField] private PlatformImage[] images;

    private static bool? cachedIsMobile;

    public static bool IsMobile
    {
        get
        {
            if (cachedIsMobile.HasValue) return cachedIsMobile.Value;

            bool touchOnly = Touchscreen.current != null && Mouse.current == null;
            cachedIsMobile = Application.isMobilePlatform || touchOnly;
            return cachedIsMobile.Value;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        cachedIsMobile = null;
    }

    private void Awake()
    {
        ApplyPlatformOverride();
        Refresh();
    }

    private void OnEnable()
    {
        ApplyPlatformOverride();
        Refresh();
    }

    private void ApplyPlatformOverride()
    {
#if UNITY_EDITOR
        if (forceMobileInEditor)
        {
            cachedIsMobile = true;
            return;
        }
#endif
        cachedIsMobile = null;
        _ = IsMobile;
    }

    public void Refresh()
    {
        if (images == null) return;

        bool mobile = IsMobile;
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i].targetImage;
            if (img == null) continue;

            Sprite chosen = mobile ? images[i].mobileSprite : images[i].pcSprite;
            if (chosen != null) img.sprite = chosen;
        }
    }
}