using UnityEngine;

/// <summary>
/// Adjusts an AudioSource and optional AudioLowPassFilter based on distance to the listener
/// so the sound feels closer as the listener approaches, while preserving a distant-source feel
/// even at the closest point.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class DistantAudioController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform listenerTransform;

    [Header("Distance Range (meters)")]
    [SerializeField, Min(0.01f)] private float farDistance = 50f;
    [SerializeField, Min(0f)] private float nearDistance = 32f;
    [SerializeField] private AnimationCurve distanceCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Volume (capped below 1 to keep a distant feel)")]
    [SerializeField, Range(0f, 1f)] private float farVolume = 0.12f;
    [SerializeField, Range(0f, 1f)] private float nearVolume = 0.42f;

    [Header("Air Absorption (AudioLowPassFilter)")]
    [SerializeField, Range(200f, 22000f)] private float farCutoffHz = 950f;
    [SerializeField, Range(200f, 22000f)] private float nearCutoffHz = 2800f;

    [Header("3D Spatial Blend")]
    [SerializeField, Range(0f, 1f)] private float farSpatialBlend = 0.9f;
    [SerializeField, Range(0f, 1f)] private float nearSpatialBlend = 0.85f;

    private AudioSource _audioSource;
    private AudioLowPassFilter _lowPassFilter;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _lowPassFilter = GetComponent<AudioLowPassFilter>();

        if (listenerTransform == null)
        {
            if (Camera.main != null)
            {
                listenerTransform = Camera.main.transform;
            }
            else
            {
                AudioListener listener = FindFirstObjectByType<AudioListener>();
                if (listener != null)
                {
                    listenerTransform = listener.transform;
                }
            }
        }

        UpdateAudioFromDistance();
    }

    private void LateUpdate()
    {
        UpdateAudioFromDistance();
    }

    private void UpdateAudioFromDistance()
    {
        if (listenerTransform == null || _audioSource == null)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, listenerTransform.position);
        float normalizedProximity = Mathf.InverseLerp(farDistance, nearDistance, distance);
        float t = distanceCurve != null ? Mathf.Clamp01(distanceCurve.Evaluate(normalizedProximity)) : normalizedProximity;

        _audioSource.volume = Mathf.Lerp(farVolume, nearVolume, t);
        _audioSource.spatialBlend = Mathf.Lerp(farSpatialBlend, nearSpatialBlend, t);

        if (_lowPassFilter != null)
        {
            _lowPassFilter.cutoffFrequency = Mathf.Lerp(farCutoffHz, nearCutoffHz, t);
        }
    }
}
