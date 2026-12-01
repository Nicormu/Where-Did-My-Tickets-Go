using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Two invisible zones: the left half and the right half of the screen.
public static class TouchZones
{
    public static bool LeftHeld => AnyTouchIn(true);
    public static bool RightHeld => AnyTouchIn(false);

    private static bool AnyTouchIn(bool left)
    {
        Touchscreen screen = Touchscreen.current;
        if (screen == null) return false;

        float middle = Screen.width * 0.5f;

        foreach (TouchControl touch in screen.touches)
        {
            if (!touch.press.isPressed) continue;

            float x = touch.position.ReadValue().x;
            if (left ? x < middle : x >= middle) return true;
        }

        return false;
    }
}