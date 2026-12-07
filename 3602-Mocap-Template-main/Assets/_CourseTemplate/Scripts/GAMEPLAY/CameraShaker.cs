using UnityEngine;

/// <summary>
/// Small camera shake used when a tree hits the ground.
/// Added to the main camera automatically by ChopVFX.ShakeCamera.
/// </summary>
public class CameraShaker : MonoBehaviour
{
    private Vector3 basePosition;
    private bool shaking;
    private float strength;
    private float duration;
    private float timeLeft;

    public void Shake(float newStrength, float newDuration)
    {
        if (!shaking)
        {
            basePosition = transform.localPosition;
            shaking = true;
            strength = 0f;
        }

        // Keep whichever shake is stronger right now.
        float current = duration > 0f ? strength * (timeLeft / duration) : 0f;
        strength = Mathf.Max(current, newStrength);
        duration = Mathf.Max(0.01f, newDuration);
        timeLeft = duration;
    }

    void LateUpdate()
    {
        if (!shaking) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            transform.localPosition = basePosition;
            shaking = false;
            duration = 0f;
            return;
        }

        float fade = timeLeft / duration;
        float t = Time.time * 25f;
        Vector3 offset = new Vector3(
            Mathf.PerlinNoise(t, 0.3f) - 0.5f,
            Mathf.PerlinNoise(0.7f, t) - 0.5f,
            0f) * 2f * strength * fade * fade;

        transform.localPosition = basePosition + transform.localRotation * offset;
    }

    void OnDisable()
    {
        if (shaking)
        {
            transform.localPosition = basePosition;
            shaking = false;
        }
    }
}
