using UnityEngine;

/// <summary>
/// Measures how fast the axe (Player_TrackedProp) is moving and draws
/// a short trail behind it while it is being swung.
///
/// ChopGame adds this to the tracked prop automatically, but you can also
/// add it yourself in the Inspector to tweak the settings.
/// </summary>
public class AxeSwing : MonoBehaviour
{
    [Header("Swing Speed")]

    [Tooltip("How long (seconds) the fastest recent speed is remembered. Helps catch quick swings.")]
    public float peakMemory = 0.15f;

    [Tooltip("Speeds above this (m/s) are treated as tracking jumps, not real swings.")]
    public float maxRealisticSpeed = 30f;

    [Header("Swing Trail")]
    public bool showTrail = true;

    [Tooltip("The trail only shows when the axe moves faster than this (m/s).")]
    public float trailMinSpeed = 2.5f;

    public float trailWidth = 0.12f;
    public float trailTime = 0.15f;
    public Color trailColor = new Color(1f, 1f, 1f, 0.55f);

    // Smoothed velocity of the axe this frame.
    public Vector3 Velocity { get; private set; }

    // Fastest velocity seen in the last peakMemory seconds.
    public Vector3 PeakVelocity { get; private set; }

    private TrackedPropController prop;
    private TrailRenderer trail;
    private Vector3 lastPosition;
    private bool wasActive;
    private float peakTime;

    void Start()
    {
        prop = GetComponent<TrackedPropController>();
        lastPosition = transform.position;

        if (showTrail)
        {
            BuildTrail();
        }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 position = transform.position;
        Vector3 rawVelocity = (position - lastPosition) / dt;
        lastPosition = position;

        bool active = prop == null || prop.IsActive();

        // Ignore the jump when tracking comes back, or any impossible speed.
        if (!active || !wasActive || rawVelocity.magnitude > maxRealisticSpeed)
        {
            rawVelocity = Vector3.zero;
        }
        wasActive = active;

        Velocity = Vector3.Lerp(Velocity, rawVelocity, 0.6f);

        if (Velocity.sqrMagnitude >= PeakVelocity.sqrMagnitude || Time.time - peakTime > peakMemory)
        {
            PeakVelocity = Velocity;
            peakTime = Time.time;
        }

        if (trail != null)
        {
            trail.emitting = showTrail && active && Velocity.magnitude > trailMinSpeed;
            if (!active) trail.Clear();
        }
    }

    void BuildTrail()
    {
        GameObject trailObject = new GameObject("AxeTrail");
        trailObject.transform.SetParent(transform, false);

        trail = trailObject.AddComponent<TrailRenderer>();
        trail.time = trailTime;
        trail.minVertexDistance = 0.02f;
        trail.sharedMaterial = ChopVFX.SoftMaterial;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.emitting = false;
        trail.widthCurve = AnimationCurve.Linear(0f, trailWidth, 1f, 0f);

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(trailColor, 0f), new GradientColorKey(trailColor, 1f) },
            new[] { new GradientAlphaKey(trailColor.a, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
    }
}
