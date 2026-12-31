using UnityEngine;

/// <summary>
/// Limits head rotation to prevent unnatural looking angles.
/// Rotates body when head reaches limit to keep tracking player.
/// Runs in LateUpdate after LookAt has applied rotation.
/// </summary>
public class HeadRotationLimiter : MonoBehaviour
{
    [Tooltip("Maximum rotation angle in either direction (degrees)")]
    [Range(0f, 180f)]
    public float maxAngle = 90f;

    [Tooltip("Body rotation speed when head hits limit (degrees/sec)")]
    [Range(0f, 180f)]
    public float bodyRotationSpeed = 30f;

    [Tooltip("Threshold to start rotating body (percentage of maxAngle)")]
    [Range(0.5f, 1f)]
    public float rotationThreshold = 0.8f;

    private Transform _bodyTransform;
    private bool _isInitialized;

    private void Start()
    {
        // Find body transform (parent's parent, or root if no Knarr component found)
        Transform current = transform.parent;
        while (current != null)
        {
            // Look for Knarr component to identify the body root
            if (current.GetComponent<Knarr>() != null)
            {
                _bodyTransform = current;
                _isInitialized = true;
                break;
            }
            current = current.parent;
        }

        if (!_isInitialized)
        {
            Debug.LogWarning($"[HeadRotationLimiter] Could not find body transform for {transform.name}");
        }
    }

    private void LateUpdate()
    {
        // Get current local rotation as euler angles
        Vector3 currentRotation = transform.localEulerAngles;

        // Normalize angles to -180 to 180 range
        float yaw = NormalizeAngle(currentRotation.y);

        // Check if we're near the rotation limit
        float threshold = maxAngle * rotationThreshold;
        bool nearLimit = Mathf.Abs(yaw) > threshold;

        // Clamp yaw (left/right head turn) to maxAngle
        float clampedYaw = Mathf.Clamp(yaw, -maxAngle, maxAngle);

        // If head is near/at limit and we can rotate body, do it
        if (nearLimit && _isInitialized && _bodyTransform != null)
        {
            // Calculate how much the head wanted to rotate beyond the limit
            float overflow = yaw - clampedYaw;

            // Rotate body to compensate
            if (Mathf.Abs(overflow) > 0.1f)
            {
                float bodyRotation = Mathf.Sign(overflow) * bodyRotationSpeed * Time.deltaTime;
                _bodyTransform.Rotate(0f, bodyRotation, 0f, Space.World);

                // Reduce head rotation as body catches up
                clampedYaw -= bodyRotation;
                clampedYaw = Mathf.Clamp(clampedYaw, -maxAngle, maxAngle);
            }
        }

        // Apply clamped rotation (keep pitch and roll unchanged)
        transform.localEulerAngles = new Vector3(
            currentRotation.x,
            clampedYaw,
            currentRotation.z
        );
    }

    /// <summary>
    /// Converts angle from 0-360 range to -180 to 180 range
    /// </summary>
    private float NormalizeAngle(float angle)
    {
        if (angle > 180f)
            return angle - 360f;
        return angle;
    }
}
