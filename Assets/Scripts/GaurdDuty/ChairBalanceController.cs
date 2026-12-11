using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ChairBalanceController : MonoBehaviour
{
    private const float DefaultMaxTiltAngle = 34f;
    private const float DefaultGravityTorque = 85f;
    private const float DefaultPlayerTorque = 155f;
    private const float DefaultDrowsinessJitter = 36f;
    private const float DefaultAngularDamping = 1.35f;
    private const float DefaultStartJitterAngle = 7f;
    private const float DefaultNoiseFrequency = 3.2f;
    private const float NodBiasSwitchInterval = 1.8f;
    private const float EdgeFallAccelerationFactor = 2.6f;
    private const float MinDestabilizingTorque = 12f;
    private const float CounterSteerBrakeRate = 6.5f;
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
    [SerializeField] private float edgeAcceleration = EdgeFallAccelerationFactor;

    public event Action<float> OnNormalizedAngleChanged;
    public event Action OnChairTipped;

    private float currentAngle;
    private float angularVelocity;
    private float nodDirection;
    private float nodTimer;
    private bool isActive;

    public void BeginBalancing()
    {
        nodDirection = UnityEngine.Random.value < PerlinCenterOffset ? InputLeftValue : InputRightValue;
        nodTimer = NodBiasSwitchInterval;
        currentAngle = nodDirection * UnityEngine.Random.Range(startJitterAngle * PerlinCenterOffset, startJitterAngle);
        angularVelocity = 0f;
        isActive = true;
        transform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
        OnNormalizedAngleChanged?.Invoke(currentAngle / maxTiltAngle);
    }

    public void ApplyDifficultyPhysics(
        float newMaxTiltAngle,
        float newGravityTorque,
        float newPlayerTorque,
        float newDrowsinessJitter)
    {
        maxTiltAngle = newMaxTiltAngle;
        gravityTorque = newGravityTorque;
        playerTorque = newPlayerTorque;
        drowsinessJitter = newDrowsinessJitter;
    }

    public void StopBalancing()
    {
        isActive = false;
    }

    private void Update()
    {
        if (!isActive) return;

        nodTimer -= Time.deltaTime;
        if (nodTimer <= 0f)
        {
            nodDirection = UnityEngine.Random.value < PerlinCenterOffset ? InputLeftValue : InputRightValue;
            nodTimer = NodBiasSwitchInterval;
        }

        float input = ReadHorizontalInput();
        float normalizedRatio = Mathf.Clamp(currentAngle / maxTiltAngle, MinNormalizedTilt, MaxNormalizedTilt);
        float leanSign = currentAngle >= 0f ? InputRightValue : InputLeftValue;

        // Gravity accelerates as the chair leans toward either edge
        float edgeMultiplier = 1f + (Mathf.Pow(Mathf.Abs(normalizedRatio), 1.5f) * edgeAcceleration);
        float gravityForce = (Mathf.Sin(currentAngle * Mathf.Deg2Rad) * gravityTorque * edgeMultiplier)
                           + (leanSign * MinDestabilizingTorque * Mathf.Abs(normalizedRatio));

        // Sustained head-nod drift + micro-jitters
        float rawNoise = Mathf.PerlinNoise(Time.time * noiseFrequency, 0f) - PerlinCenterOffset;
        float sustainedNod = nodDirection * drowsinessJitter * PerlinCenterOffset;
        float jitter = sustainedNod + (rawNoise * SymmetricRangeMultiplier * drowsinessJitter);

        float playerForce = -input * playerTorque;
        float torque = gravityForce + jitter + playerForce;

        // Brake momentum quickly when player actively counter-steers against current fall velocity
        bool isCounterSteering = Mathf.Abs(input) > 0f && Mathf.Sign(playerForce) != Mathf.Sign(angularVelocity);
        if (isCounterSteering)
            angularVelocity *= Mathf.Clamp01(1f - CounterSteerBrakeRate * Time.deltaTime);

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