using System;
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

    public event Action Shaken;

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
        if (!DeviceSpriteSwitcher.IsMobile) return;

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
        if (Accelerometer.current != null && Accelerometer.current.enabled)
        {
            acceleration = Accelerometer.current.acceleration.ReadValue();
            return true;
        }

        if (SystemInfo.supportsAccelerometer)
        {
            acceleration = Input.acceleration;
            return true;
        }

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