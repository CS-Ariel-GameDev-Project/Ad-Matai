using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ChairBalanceController : MonoBehaviour
{
    private const float DefaultMaxTiltAngle = 38f;
    private const float DefaultGravityTorque = 32f;
    private const float DefaultPlayerTorque = 85f;
    private const float DefaultDrowsinessJitter = 14f;
    private const float DefaultAngularDamping = 2.5f;
    private const float DefaultStartJitterAngle = 4f;
    private const float DefaultNoiseFrequency = 2.2f;
    private const float PerlinCenterOffset = 0.5f;
    private const float SymmetricRangeMultiplier = 2f;
    private const float MinNormalizedTilt = -1f;
    private const float MaxNormalizedTilt = 1f;
    private const float InputLeftValue = -1f;
    private const float InputRightValue = 1f;

    [Header("Balance Physics")]
    [SerializeField] private float maxTiltAngle = DefaultMaxTiltAngle;
    [SerializeField] private float gravityTorque = DefaultGravityTorque;
    [SerializeField] private float playerTorque = DefaultPlayerTorque;
    [SerializeField] private float drowsinessJitter = DefaultDrowsinessJitter;
    [SerializeField] private float angularDamping = DefaultAngularDamping;
    [SerializeField] private float startJitterAngle = DefaultStartJitterAngle;
    [SerializeField] private float noiseFrequency = DefaultNoiseFrequency;

    public event Action<float> OnNormalizedAngleChanged;
    public event Action OnChairTipped;

    private float currentAngle;
    private float angularVelocity;
    private bool isActive;

    public void BeginBalancing()
    {
        currentAngle = UnityEngine.Random.Range(-startJitterAngle, startJitterAngle);
        angularVelocity = 0f;
        isActive = true;
        transform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
        OnNormalizedAngleChanged?.Invoke(currentAngle / maxTiltAngle);
    }

    public void StopBalancing()
    {
        isActive = false;
    }

    private void Update()
    {
        if (!isActive) return;

        float input = ReadHorizontalInput();
        float gravityForce = Mathf.Sin(currentAngle * Mathf.Deg2Rad) * gravityTorque;
        float rawNoise = Mathf.PerlinNoise(Time.time * noiseFrequency, 0f) - PerlinCenterOffset;
        float jitter = rawNoise * SymmetricRangeMultiplier * drowsinessJitter;

        float torque = gravityForce + jitter - (input * playerTorque);

        angularVelocity += torque * Time.deltaTime;
        angularVelocity *= Mathf.Clamp01(1f - angularDamping * Time.deltaTime);
        currentAngle += angularVelocity * Time.deltaTime;

        transform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);

        float normalized = Mathf.Clamp(currentAngle / maxTiltAngle, MinNormalizedTilt, MaxNormalizedTilt);
        OnNormalizedAngleChanged?.Invoke(normalized);

        if (Mathf.Abs(currentAngle) >= maxTiltAngle)
        {
            isActive = false;
            OnChairTipped?.Invoke();
        }
    }

    private float ReadHorizontalInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return 0f;

        float value = 0f;
        if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed)
            value += InputLeftValue;
        if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed)
            value += InputRightValue;

        return value;
    }
}