using UnityEngine;

[RequireComponent(typeof(Camera))]
public class AspectRatioEnforcer : MonoBehaviour
{
    [SerializeField] private Vector2 targetAspect = new Vector2(16f, 9f);
    [SerializeField] private Color barColor = Color.black;

    private Camera cam;
    private Camera backgroundCam;
    private int lastWidth;
    private int lastHeight;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        CreateBackgroundCamera();
        UpdateViewport();
    }

    private void LateUpdate()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight)
        {
            UpdateViewport();
        }
    }

    private void CreateBackgroundCamera()
    {
        GameObject bgObj = new GameObject("LetterboxCamera");
        bgObj.transform.SetParent(transform);
        backgroundCam = bgObj.AddComponent<Camera>();
        backgroundCam.depth = cam.depth - 1;
        backgroundCam.clearFlags = CameraClearFlags.SolidColor;
        backgroundCam.backgroundColor = barColor;
        backgroundCam.cullingMask = 0;
    }

    private void UpdateViewport()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        if (lastHeight <= 0 || targetAspect.y <= 0f) return;

        float desiredAspect = targetAspect.x / targetAspect.y;
        float windowAspect = (float)lastWidth / lastHeight;
        float scaleHeight = windowAspect / desiredAspect;

        if (scaleHeight < 1f)
        {
            Rect rect = cam.rect;
            rect.width = 1f;
            rect.height = scaleHeight;
            rect.x = 0f;
            rect.y = (1f - scaleHeight) * 0.5f;
            cam.rect = rect;
        }
        else
        {
            float scaleWidth = 1f / scaleHeight;
            Rect rect = cam.rect;
            rect.width = scaleWidth;
            rect.height = 1f;
            rect.x = (1f - scaleWidth) * 0.5f;
            rect.y = 0f;
            cam.rect = rect;
        }
    }
}