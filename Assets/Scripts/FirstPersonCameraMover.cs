using UnityEngine;

/// <summary>
/// Moves the camera in three sequential phases to simulate walking to a spot
/// and then lying down: (1) translate position with first-person head bobbing,
/// (2) wait at the destination, and (3) rotate to the target orientation.
/// </summary>
public class FirstPersonCameraMover : MonoBehaviour
{
    private enum Phase
    {
        Idle,
        StartDelay,
        MovingPosition,
        WaitingBeforeRotate,
        Rotating,
        Completed
    }

    [Header("Path (Inspector Local Space by default)")]
    [SerializeField] private Vector3 startPosition = new Vector3(18.87f, 7.65f, 19.69f);
    [SerializeField] private Vector3 startEulerAngles = new Vector3(6.19f, 5.965f, -3.035f);

    [SerializeField] private Vector3 endPosition = new Vector3(21.4f, 5.8f, 36.2f);
    [SerializeField] private Vector3 endEulerAngles = new Vector3(-60.975f, 11.744f, -6.228f);

    [SerializeField] private bool useLocalSpace = true;

    [Header("Timing")]
    [SerializeField] private bool playOnStart = true;
    [SerializeField, Min(0f)] private float startDelay = 0.5f;
    [SerializeField, Min(0.01f)] private float moveDuration = 8.0f;
    [SerializeField, Min(0f)] private float waitBeforeRotateDuration = 2.0f;
    [SerializeField, Min(0.01f)] private float rotateDuration = 2.5f;

    [Header("Easing Curves")]
    [SerializeField] private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private AnimationCurve lookCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("First-Person Head Bob (during position movement)")]
    [SerializeField] private bool enableHeadBob = true;
    [SerializeField, Min(0.1f)] private float stepFrequency = 1.8f;
    [SerializeField, Min(0f)] private float bobVerticalAmplitude = 0.06f;
    [SerializeField, Min(0f)] private float bobHorizontalAmplitude = 0.03f;
    [SerializeField, Min(0f)] private float bobRollAmplitude = 0.6f;

    private Phase _phase = Phase.Idle;
    private float _phaseElapsed;

    private Quaternion _startRotation;
    private Quaternion _endRotation;

    private void Start()
    {
        if (playOnStart)
        {
            StartMovement();
        }
    }

    /// <summary>
    /// Places the camera at the starting pose and begins the walk-then-lie-down sequence.
    /// </summary>
    public void StartMovement()
    {
        _startRotation = Quaternion.Euler(startEulerAngles);
        _endRotation = Quaternion.Euler(endEulerAngles);

        _phaseElapsed = 0f;
        _phase = startDelay > 0f ? Phase.StartDelay : Phase.MovingPosition;

        ApplyPose(startPosition, _startRotation);
    }

    /// <summary>
    /// Resets the camera immediately to the starting pose without moving.
    /// </summary>
    public void ResetToStart()
    {
        _phase = Phase.Idle;
        _phaseElapsed = 0f;
        _startRotation = Quaternion.Euler(startEulerAngles);
        ApplyPose(startPosition, _startRotation);
    }

    private void Update()
    {
        if (_phase == Phase.Idle || _phase == Phase.Completed)
        {
            return;
        }

        _phaseElapsed += Time.deltaTime;

        switch (_phase)
        {
            case Phase.StartDelay:
                if (_phaseElapsed >= startDelay)
                {
                    _phaseElapsed -= startDelay;
                    _phase = Phase.MovingPosition;
                }
                break;

            case Phase.MovingPosition:
                UpdatePositionPhase();
                break;

            case Phase.WaitingBeforeRotate:
                if (_phaseElapsed >= waitBeforeRotateDuration)
                {
                    _phaseElapsed -= waitBeforeRotateDuration;
                    _phase = Phase.Rotating;
                }
                break;

            case Phase.Rotating:
                UpdateRotationPhase();
                break;
        }
    }

    private void UpdatePositionPhase()
    {
        float duration = Mathf.Max(0.01f, moveDuration);
        float t = Mathf.Clamp01(_phaseElapsed / duration);
        float posT = moveCurve != null ? moveCurve.Evaluate(t) : t;

        Vector3 currentPos = Vector3.Lerp(startPosition, endPosition, posT);
        Quaternion currentRot = _startRotation;

        if (enableHeadBob && t > 0f && t < 1f)
        {
            ApplyHeadBob(t, _phaseElapsed, ref currentPos, ref currentRot);
        }

        ApplyPose(currentPos, currentRot);

        if (t >= 1f)
        {
            ApplyPose(endPosition, _startRotation);
            _phaseElapsed = 0f;
            _phase = waitBeforeRotateDuration > 0f ? Phase.WaitingBeforeRotate : Phase.Rotating;
        }
    }

    private void UpdateRotationPhase()
    {
        float duration = Mathf.Max(0.01f, rotateDuration);
        float t = Mathf.Clamp01(_phaseElapsed / duration);
        float rotT = lookCurve != null ? lookCurve.Evaluate(t) : t;

        Quaternion currentRot = Quaternion.Slerp(_startRotation, _endRotation, rotT);
        ApplyPose(endPosition, currentRot);

        if (t >= 1f)
        {
            _phase = Phase.Completed;
        }
    }

    private void ApplyHeadBob(float normalizedTime, float walkTime, ref Vector3 position, ref Quaternion rotation)
    {
        // Fade head bob smoothly in at start and out at arrival so start/end poses stay exact.
        float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(normalizedTime, 1f - normalizedTime) * 5f);

        // Two steps = one full left-right sway cycle.
        float stepCycle = walkTime * stepFrequency * Mathf.PI;
        float verticalBob = (1f - Mathf.Cos(stepCycle * 2f)) * 0.5f * bobVerticalAmplitude;
        float horizontalSway = Mathf.Sin(stepCycle) * bobHorizontalAmplitude;
        float rollSway = Mathf.Sin(stepCycle) * bobRollAmplitude;

        Vector3 horizontalRight = rotation * Vector3.right;
        horizontalRight.y = 0f;
        if (horizontalRight.sqrMagnitude > 0.0001f)
        {
            horizontalRight.Normalize();
        }
        else
        {
            horizontalRight = Vector3.right;
        }

        position += Vector3.up * (verticalBob * fade) + horizontalRight * (horizontalSway * fade);
        rotation *= Quaternion.Euler(0f, 0f, rollSway * fade);
    }

    private void ApplyPose(Vector3 position, Quaternion rotation)
    {
        if (useLocalSpace)
        {
            transform.localPosition = position;
            transform.localRotation = rotation;
        }
        else
        {
            transform.position = position;
            transform.rotation = rotation;
        }
    }
}
