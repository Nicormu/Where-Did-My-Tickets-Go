using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class IntroController : MonoBehaviour
{
    [SerializeField] private CRTEffect crtEffect;
    [SerializeField] private Button startButton;
    [SerializeField] private string menuSceneName = "Menu";

    private enum State { WaitingForClick, Playing, Loading }

    private State state = State.WaitingForClick;
    private int startFrame;

    private void Start()
    {
        startButton.onClick.AddListener(OnStartClicked);

        // So Enter or Space also work on the button.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }
    }

    private void OnDestroy()
    {
        startButton.onClick.RemoveListener(OnStartClicked);
    }

    private void Update()
    {
        // The frame check avoids skipping with the same press that started the intro.
        if (state == State.Playing && Time.frameCount > startFrame && SkipPressed())
        {
            LoadMenu();
        }
    }

    private void OnStartClicked()
    {
        if (state != State.WaitingForClick) return;

        state = State.Playing;
        startFrame = Time.frameCount;
        startButton.gameObject.SetActive(false);
        crtEffect.PlayTurnOn(LoadMenu);
    }

    private void LoadMenu()
    {
        if (state == State.Loading) return;

        state = State.Loading;
        SceneManager.LoadScene(menuSceneName);
    }

    private static bool SkipPressed()
    {
#if ENABLE_INPUT_SYSTEM
        bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool touch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        return key || mouse || touch;
#else
        return Input.anyKeyDown;
#endif
    }
}