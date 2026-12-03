using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ShakeDetector : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private float shakeThreshold = 2.6f;
    [SerializeField] private float requiredDuration = 0.25f;
    [SerializeField] private float cooldown = 2f;
    [SerializeField] private float lowPassFilterFactor = 0.1f;

    [Header("Events")]
    [SerializeField] private UnityEvent onShakeTriggered;

    private Vector3 lowPassValue;
    private bool initialized;
    private float shakeTimer;
    private float cooldownTimer;

#if UNITY_WEBGL && !UNITY_EDITOR
    // Defined in Plugins/WebGL/ShakeSensor.jslib.
    [DllImport("__Internal")]
    private static extern void ShakeSensor_Start();
    [DllImport("__Internal")]
    private static extern int ShakeSensor_HasData();
    [DllImport("__Internal")]
    private static extern float ShakeSensor_GetX();
    [DllImport("__Internal")]
    private static extern float ShakeSensor_GetY();
    [DllImport("__Internal")]
    private static extern float ShakeSensor_GetZ();
#endif

    public event Action Shaken;

    // In the browser the sensor itself decides, a desktop never sends data.
    private static bool SensorAllowed
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return DeviceSpriteSwitcher.IsMobile;
#endif
        }
    }

    private void OnValidate()
    {
        shakeThreshold = Mathf.Max(0.5f, shakeThreshold);
        requiredDuration = Mathf.Max(0.05f, requiredDuration);
        cooldown = Mathf.Max(0.1f, cooldown);
        lowPassFilterFactor = Mathf.Clamp(lowPassFilterFactor, 0.01f, 0.9f);
    }

    private void OnEnable()
    {
        EnableAccelerometer();

#if UNITY_WEBGL && !UNITY_EDITOR
        ShakeSensor_Start();
#endif

        initialized = false;
        shakeTimer = 0f;
    }

    private void EnableAccelerometer()
    {
        if (Accelerometer.current != null && !Accelerometer.current.enabled)
        {
            InputSystem.EnableDevice(Accelerometer.current);
        }
    }

    private void Update()
    {
        if (!SensorAllowed) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= dt;
            return;
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            EnableAccelerometer();
        }

        if (!TryReadAcceleration(out Vector3 acceleration)) return;

        if (!initialized)
        {
            lowPassValue = acceleration;
            initialized = true;
            return;
        }

        lowPassValue = Vector3.Lerp(lowPassValue, acceleration, lowPassFilterFactor);
        Vector3 delta = acceleration - lowPassValue;

        if (delta.sqrMagnitude >= shakeThreshold * shakeThreshold)
        {
            shakeTimer += dt;
            if (shakeTimer >= requiredDuration)
            {
                shakeTimer = 0f;
                cooldownTimer = cooldown;
                Shaken?.Invoke();
                onShakeTriggered?.Invoke();
            }
        }
        else
        {
            shakeTimer = Mathf.Max(0f, shakeTimer - dt * 2f);
        }
    }

    private bool TryReadAcceleration(out Vector3 acceleration)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // The Input System has no sensors in the browser, so it comes from the jslib.
        if (ShakeSensor_HasData() == 1)
        {
            acceleration = new Vector3(ShakeSensor_GetX(), ShakeSensor_GetY(), ShakeSensor_GetZ());
            return true;
        }
#else
        if (Accelerometer.current != null && Accelerometer.current.enabled)
        {
            acceleration = Accelerometer.current.acceleration.ReadValue();
            return true;
        }
#endif

        acceleration = Vector3.zero;
        return false;
    }

#if UNITY_EDITOR
    [ContextMenu("Simulate Shake")]
    private void SimulateShake()
    {
        if (!Application.isPlaying) return;
        Shaken?.Invoke();
        onShakeTriggered?.Invoke();
    }
#endif
}