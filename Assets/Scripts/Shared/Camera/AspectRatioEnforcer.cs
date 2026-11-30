using UnityEngine;

[RequireComponent(typeof(Camera))]
public class AspectRatioEnforcer : MonoBehaviour
{
    // Relación de aspecto objetivo (16:9)
    public float targetAspect = 16.0f / 9.0f;

    private Camera cam;
    private int lastScreenWidth = 0;
    private int lastScreenHeight = 0;

    void Start()
    {
        cam = GetComponent<Camera>();
        UpdateCrop();
    }

    void Update()
    {
        // Solo recalculamos si el usuario cambia el tamaño de la ventana o entra en pantalla completa
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            UpdateCrop();
        }
    }

    public void UpdateCrop()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        // Relación de aspecto actual de la ventana/monitor
        float windowAspect = (float)Screen.width / (float)Screen.height;

        // Proporción entre la pantalla actual y nuestro objetivo 16:9
        float scaleHeight = windowAspect / targetAspect;

        Rect rect = cam.rect;

        if (scaleHeight < 1.0f)
        {
            // La pantalla es más alta/cuadrada que 16:9 -> Barras arriba y abajo (Letterbox)
            rect.width = 1.0f;
            rect.height = scaleHeight;
            rect.x = 0;
            rect.y = (1.0f - scaleHeight) / 2.0f;
        }
        else
        {
            // La pantalla es más ancha que 16:9 (ej. Ultrawide 21:9) -> Barras a los lados (Pillarbox)
            float scaleWidth = 1.0f / scaleHeight;

            rect.width = scaleWidth;
            rect.height = 1.0f;
            rect.x = (1.0f - scaleWidth) / 2.0f;
            rect.y = 0;
        }

        cam.rect = rect;
    }
}