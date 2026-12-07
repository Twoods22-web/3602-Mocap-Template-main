using System.Collections;
using UnityEngine;

/// <summary>
/// A tree that can be chopped down with the axe (Player_TrackedProp).
///
/// When the active axe hits the tree:
/// - wood chips fly out of the cut
/// - the tree tips over away from the swing, bounces on the ground
///   and throws up dust and leaves
/// - the score goes up and ChopGame is told so it can grow a new tree
/// - after a moment the fallen tree sinks away
///
/// ChopGame adds this to trees automatically. A trigger hitbox is
/// created from the size of the tree's mesh.
/// </summary>
public class ChoppableTree : MonoBehaviour
{
    [Header("Chopping")]

    [Tooltip("How many axe hits it takes to bring the tree down.")]
    public int hitsToChop = 1;

    [Tooltip("Points added to the score for each tree chopped down.")]
    public int points = 1;

    [Tooltip("Minimum time between two hits counting.")]
    public float hitCooldown = 0.3f;

    [Header("Falling")]
    public float fallDuration = 1.1f;
    public float lieOnGroundTime = 1.8f;
    public float sinkDuration = 0.8f;

    [Header("Hitbox")]

    [Tooltip("Hitbox width as a fraction of the tree's full width.")]
    [Range(0.1f, 1f)]
    public float hitboxWidth = 0.6f;

    [Tooltip("The hitbox is at least this tall (world units), so the axe at prop height can reach it.")]
    public float minHitboxHeight = 2f;

    [Tooltip("The hitbox is at least this wide (world units).")]
    public float minHitboxWidth = 0.5f;

    // True once the tree has started falling.
    public bool IsChopped { get; private set; }

    // False while the tree is still growing out of the ground.
    public bool IsReady { get; private set; } = true;

    private ChopGame game;
    private BoxCollider hitbox;
    private bool initialized;

    private Vector3 fullScale;
    private Vector3 basePoint;     // world position of the bottom-centre of the tree
    private float height;          // world height
    private float canopyRadius;    // world radius of the widest part
    private Vector3 fallenTip;     // where the top of the tree ends up after falling

    private int hits;
    private float lastHitTime = -10f;
    private Coroutine wobbleRoutine;

    void Start()
    {
        // Trees placed by hand without ChopGame still work on their own.
        if (!initialized)
        {
            Init(ChopGame.instance, false);
        }
    }

    /// <summary>
    /// Sets up the hitbox and, for new trees, plays the grow animation.
    /// Called by ChopGame.
    /// </summary>
    public void Init(ChopGame owner, bool growFromGround)
    {
        if (initialized) return;
        initialized = true;

        game = owner;
        fullScale = transform.localScale;

        MeasureTree();
        BuildHitbox();

        if (growFromGround)
        {
            StartCoroutine(Grow());
        }
    }

    /// <summary>
    /// Flat distance from a point to this tree. Fallen trees count
    /// along their whole trunk so new trees don't grow under them.
    /// </summary>
    public float FlatDistanceTo(Vector3 point)
    {
        Vector3 a = Flat(basePoint);
        Vector3 p = Flat(point);

        if (!IsChopped)
        {
            return Vector3.Distance(a, p);
        }

        Vector3 b = Flat(fallenTip);
        Vector3 ab = b - a;
        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return Vector3.Distance(a + ab * t, p);
    }

    // ---------------------------------------
    // HITTING
    // ---------------------------------------

    void OnTriggerEnter(Collider other)
    {
        TryHit(other);
    }

    void TryHit(Collider other)
    {
        if (IsChopped || !IsReady) return;

        // No chopping once the timer has run out.
        if (GameManager.instance != null && !GameManager.instance.gameRunning) return;

        TrackedPropController prop = other.GetComponentInParent<TrackedPropController>();
        if (prop == null || !prop.IsActive()) return;

        if (Time.time - lastHitTime < hitCooldown) return;
        lastHitTime = Time.time;

        AxeSwing swing = prop.GetComponent<AxeSwing>();
        Vector3 swingVelocity = swing != null ? swing.PeakVelocity : Vector3.zero;

        // With the real axe, a gentle touch only makes the tree wobble.
        if (game != null && game.SwingRequired() && swingVelocity.magnitude < game.minSwingSpeed)
        {
            Wobble(2f);
            return;
        }

        Vector3 axePoint = other.bounds.center;
        Vector3 fallDirection = PickFallDirection(axePoint, swingVelocity);
        Vector3 hitPoint = hitbox.ClosestPoint(axePoint);

        ChopVFX.WoodChips(hitPoint, fallDirection, basePoint.y,
            game != null ? game.woodColor : new Color(0.82f, 0.66f, 0.42f),
            game != null ? game.barkColor : new Color(0.36f, 0.24f, 0.14f));

        if (game != null) game.PlayChopSound();
        else if (AudioManager.instance != null) AudioManager.instance.PlayScoreSound();

        hits++;
        if (hits >= hitsToChop)
        {
            StartCoroutine(Fall(fallDirection));
        }
        else
        {
            Wobble(6f);
        }
    }

    Vector3 PickFallDirection(Vector3 axePoint, Vector3 swingVelocity)
    {
        // Fall the way the axe was swinging...
        Vector3 dir = Flat(swingVelocity);
        if (dir.magnitude > 0.5f) return dir.normalized;

        // ...otherwise fall away from the axe...
        dir = Flat(basePoint - axePoint);
        if (dir.sqrMagnitude > 0.0001f) return dir.normalized;

        // ...or just pick a random direction.
        float angle = Random.Range(0f, Mathf.PI * 2f);
        return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
    }

    // ---------------------------------------
    // ANIMATIONS
    // ---------------------------------------

    IEnumerator Fall(Vector3 direction)
    {
        IsChopped = true;
        hitbox.enabled = false;

        if (wobbleRoutine != null)
        {
            StopCoroutine(wobbleRoutine);
            wobbleRoutine = null;
        }

        if (GameManager.instance != null)
        {
            GameManager.instance.AddScore(points);
        }

        if (game != null)
        {
            game.OnTreeChopped(this);
        }

        Color leaf = game != null ? game.leafColor : new Color(0.22f, 0.45f, 0.2f);
        Color dust = game != null ? game.dustColor : new Color(0.55f, 0.48f, 0.36f, 0.5f);

        // Needles shaken loose as the tree starts to go.
        ChopVFX.LeafBurst(basePoint + Vector3.up * height * 0.65f, canopyRadius * 0.6f, 12, basePoint.y, leaf);

        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;
        Vector3 axis = Vector3.Cross(Vector3.up, direction).normalized;

        // Hinge on the edge of the trunk so the tree lands on top of the ground.
        Vector3 pivot = basePoint + direction * canopyRadius * 0.12f;

        // The canopy stops the tree a little short of lying flat.
        float restAngle = 90f - Mathf.Rad2Deg * Mathf.Atan2(canopyRadius * 0.5f, height);
        fallenTip = pivot + Quaternion.AngleAxis(restAngle, axis) * Vector3.up * height;

        // Starts slowly, then speeds up like it's really falling.
        float t = 0f;
        while (t < fallDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fallDuration);
            float angle = restAngle * (0.04f * k + 0.96f * k * k * k);
            RotateAroundPivot(startPosition, startRotation, pivot, axis, angle);
            yield return null;
        }

        // Impact.
        RotateAroundPivot(startPosition, startRotation, pivot, axis, restAngle);
        Vector3 trunkStart = pivot + direction * height * 0.1f;
        ChopVFX.DustAlongLine(trunkStart, fallenTip, dust);
        ChopVFX.LeafBurst(Vector3.Lerp(pivot, fallenTip, 0.6f) + Vector3.up * 0.2f, canopyRadius, 35, basePoint.y, leaf);

        if (game == null || game.cameraShake)
        {
            ChopVFX.ShakeCamera(0.08f, 0.35f);
        }
        if (game != null) game.PlayFallSound();

        // Two small bounces.
        yield return Bounce(startPosition, startRotation, pivot, axis, restAngle, 7f, 0.28f);
        yield return Bounce(startPosition, startRotation, pivot, axis, restAngle, 2.5f, 0.18f);

        yield return new WaitForSeconds(lieOnGroundTime);

        // Sink away into the grass.
        ChopVFX.DustAlongLine(trunkStart, fallenTip, new Color(dust.r, dust.g, dust.b, dust.a * 0.6f));
        Vector3 lyingPosition = transform.position;
        Vector3 lyingScale = transform.localScale;
        t = 0f;
        while (t < sinkDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / sinkDuration);
            float eased = k * k;
            transform.localScale = lyingScale * (1f - eased);
            transform.position = lyingPosition + Vector3.down * canopyRadius * eased;
            yield return null;
        }

        if (game != null)
        {
            game.OnTreeRemoved(this);
        }
        Destroy(gameObject);
    }

    IEnumerator Bounce(Vector3 startPosition, Quaternion startRotation, Vector3 pivot, Vector3 axis,
        float restAngle, float bounceDegrees, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float angle = restAngle - bounceDegrees * Mathf.Sin(k * Mathf.PI);
            RotateAroundPivot(startPosition, startRotation, pivot, axis, angle);
            yield return null;
        }
        RotateAroundPivot(startPosition, startRotation, pivot, axis, restAngle);
    }

    void RotateAroundPivot(Vector3 startPosition, Quaternion startRotation, Vector3 pivot, Vector3 axis, float angle)
    {
        Quaternion q = Quaternion.AngleAxis(angle, axis);
        transform.rotation = q * startRotation;
        transform.position = pivot + q * (startPosition - pivot);
    }

    IEnumerator Grow()
    {
        IsReady = false;
        hitbox.enabled = false;

        if (game != null)
        {
            ChopVFX.SproutBurst(basePoint, Mathf.Max(0.3f, canopyRadius), game.grassColor, game.barkColor, game.dustColor);
        }

        float duration = game != null ? game.growDuration : 0.8f;
        transform.localScale = Vector3.zero;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            transform.localScale = fullScale * EaseOutBack(k);

            // Choppable once it's mostly grown.
            if (!IsReady && k > 0.6f)
            {
                IsReady = true;
                hitbox.enabled = true;
            }
            yield return null;
        }

        transform.localScale = fullScale;
        IsReady = true;
        hitbox.enabled = true;
    }

    void Wobble(float degrees)
    {
        if (IsChopped) return;
        if (wobbleRoutine != null) StopCoroutine(wobbleRoutine);
        wobbleRoutine = StartCoroutine(WobbleRoutine(degrees));
    }

    IEnumerator WobbleRoutine(float degrees)
    {
        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;
        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector3 axis = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

        const float duration = 0.45f;
        float t = 0f;
        while (t < duration && !IsChopped)
        {
            t += Time.deltaTime;
            float k = t / duration;
            float angle = degrees * Mathf.Sin(k * Mathf.PI * 4f) * (1f - k);
            RotateAroundPivot(startPosition, startRotation, basePoint, axis, angle);
            yield return null;
        }

        if (!IsChopped)
        {
            transform.SetPositionAndRotation(startPosition, startRotation);
        }
        wobbleRoutine = null;
    }

    // ---------------------------------------
    // SETUP
    // ---------------------------------------

    // Works out the tree's size from its meshes.
    void MeasureTree()
    {
        Bounds world = new Bounds(transform.position, Vector3.zero);
        bool any = false;

        foreach (MeshFilter mf in GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            EncapsulateCorners(ref world, ref any, mf.sharedMesh.bounds, mf.transform.localToWorldMatrix);
        }

        if (!any)
        {
            world = new Bounds(transform.position + Vector3.up, new Vector3(1f, 2f, 1f));
        }

        basePoint = new Vector3(transform.position.x, world.min.y, transform.position.z);
        height = Mathf.Max(0.5f, world.size.y);
        canopyRadius = Mathf.Max(0.2f, Mathf.Max(world.size.x, world.size.z) * 0.5f);
    }

    // Adds a trigger box around the trunk and lower canopy.
    void BuildHitbox()
    {
        Bounds local = new Bounds(Vector3.zero, Vector3.zero);
        bool any = false;

        foreach (MeshFilter mf in GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            EncapsulateCorners(ref local, ref any, mf.sharedMesh.bounds, LocalMatrix(mf.transform));
        }

        if (!any)
        {
            local = new Bounds(Vector3.up, new Vector3(1f, 2f, 1f));
        }

        Vector3 scale = transform.lossyScale;
        float sx = Mathf.Max(0.0001f, Mathf.Abs(scale.x));
        float sy = Mathf.Max(0.0001f, Mathf.Abs(scale.y));
        float sz = Mathf.Max(0.0001f, Mathf.Abs(scale.z));

        Vector3 size = new Vector3(
            Mathf.Max(local.size.x * hitboxWidth, minHitboxWidth / sx),
            Mathf.Max(local.size.y, minHitboxHeight / sy),
            Mathf.Max(local.size.z * hitboxWidth, minHitboxWidth / sz));

        hitbox = gameObject.AddComponent<BoxCollider>();
        hitbox.isTrigger = true;
        hitbox.size = size;
        hitbox.center = new Vector3(local.center.x, local.min.y + size.y * 0.5f, local.center.z);
    }

    // Transform of a child relative to this tree, built without inverting
    // anything (so it still works if the tree's scale is zero).
    Matrix4x4 LocalMatrix(Transform child)
    {
        Matrix4x4 m = Matrix4x4.identity;
        for (Transform t = child; t != null && t != transform; t = t.parent)
        {
            m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m;
        }
        return m;
    }

    static void EncapsulateCorners(ref Bounds bounds, ref bool any, Bounds meshBounds, Matrix4x4 matrix)
    {
        Vector3 c = meshBounds.center;
        Vector3 e = meshBounds.extents;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = c + new Vector3(
                (i & 1) == 0 ? -e.x : e.x,
                (i & 2) == 0 ? -e.y : e.y,
                (i & 4) == 0 ? -e.z : e.z);
            Vector3 p = matrix.MultiplyPoint3x4(corner);

            if (!any)
            {
                bounds = new Bounds(p, Vector3.zero);
                any = true;
            }
            else
            {
                bounds.Encapsulate(p);
            }
        }
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float x = k - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
