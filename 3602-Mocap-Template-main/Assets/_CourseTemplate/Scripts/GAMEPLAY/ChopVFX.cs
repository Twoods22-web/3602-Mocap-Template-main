using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the particle effects for the tree chopping game in code,
/// so no extra prefabs or textures are needed.
///
/// Every effect is a one-shot particle system that destroys itself
/// when it finishes.
/// </summary>
public static class ChopVFX
{
    static Material softMaterial;
    static Material solidMaterial;
    static Texture2D softDot;
    static Mesh cubeMesh;

    // ---------------------------------------
    // PUBLIC EFFECTS
    // ---------------------------------------

    /// <summary>
    /// Wood chips and sawdust flying out of the spot where the axe hit.
    /// </summary>
    public static void WoodChips(Vector3 hitPoint, Vector3 swingDirection, float groundY, Color wood, Color bark)
    {
        Vector3 flat = Flatten(swingDirection);
        if (flat == Vector3.zero) flat = Vector3.forward;

        // Chips fly up and back out of the cut.
        Vector3 aim = (Vector3.up * 0.8f - flat * 0.6f).normalized;

        ParticleSystem chips = NewSystem("FX_WoodChips", hitPoint, Quaternion.LookRotation(aim), true);
        var main = chips.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f);
        main.gravityModifier = 1.6f;
        main.startColor = new ParticleSystem.MinMaxGradient(wood, bark);
        SetChipSize(main, 0.02f, 0.06f, 0.01f, 0.025f, 0.04f, 0.1f);
        RandomRotation(main);
        Burst(chips, 22);

        var shape = chips.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 55f;
        shape.radius = 0.05f;

        Tumble(chips, 8f);
        ShrinkAtEnd(chips);
        GroundBounce(chips, groundY);
        Play(chips);

        // A light puff of sawdust.
        Color dust = Color.Lerp(wood, Color.white, 0.3f);
        dust.a = 0.6f;
        ParticleSystem sawdust = NewSystem("FX_Sawdust", hitPoint, Quaternion.LookRotation(aim), false);
        var sMain = sawdust.main;
        sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
        sMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        sMain.gravityModifier = 0.2f;
        sMain.startColor = dust;
        Burst(sawdust, 12);
        var sShape = sawdust.shape;
        sShape.shapeType = ParticleSystemShapeType.Cone;
        sShape.angle = 70f;
        sShape.radius = 0.05f;
        FadeOut(sawdust, 1.6f);
        Play(sawdust);
    }

    /// <summary>
    /// Needles and leaves shaken loose from the tree.
    /// </summary>
    public static void LeafBurst(Vector3 center, float radius, int count, float groundY, Color leaf)
    {
        ParticleSystem leaves = NewSystem("FX_Leaves", center, Quaternion.identity, true);
        var main = leaves.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.5f);
        main.gravityModifier = 0.35f;
        main.startColor = new ParticleSystem.MinMaxGradient(leaf, Color.Lerp(leaf, Color.black, 0.35f));
        SetChipSize(main, 0.04f, 0.08f, 0.005f, 0.01f, 0.02f, 0.05f);
        RandomRotation(main);
        Burst(leaves, count);

        var shape = leaves.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = Mathf.Max(0.1f, radius);

        // Air drag so the leaves flutter down instead of dropping like stones.
        var limit = leaves.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 2f;

        var noise = leaves.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.8f;

        Tumble(leaves, 5f);
        ShrinkAtEnd(leaves);
        GroundBounce(leaves, groundY);
        Play(leaves);
    }

    /// <summary>
    /// A dust cloud along the length of a tree that just hit the ground.
    /// </summary>
    public static void DustAlongLine(Vector3 from, Vector3 to, Color dust)
    {
        Vector3 line = to - from;
        float length = line.magnitude;
        if (length < 0.01f) return;

        Quaternion rotation = Quaternion.FromToRotation(Vector3.right, line / length);
        ParticleSystem cloud = NewSystem("FX_Dust", (from + to) * 0.5f, rotation, false);

        var main = cloud.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.gravityModifier = -0.04f;
        main.startColor = dust;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        Burst(cloud, Mathf.Clamp(Mathf.RoundToInt(length * 18f), 15, 60));

        var shape = cloud.shape;
        shape.shapeType = ParticleSystemShapeType.SingleSidedEdge;
        shape.radius = length * 0.5f;
        shape.randomDirectionAmount = 1f;

        var limit = cloud.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 1.5f;

        var size = cloud.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.5f));

        FadeOut(cloud, 1f);
        Play(cloud);
    }

    /// <summary>
    /// Dirt clumps, grass blades and a dust ring when a new tree pops out of the ground.
    /// </summary>
    public static void SproutBurst(Vector3 groundPoint, float radius, Color grass, Color dirt, Color dust)
    {
        float groundY = groundPoint.y;
        Quaternion up = Quaternion.LookRotation(Vector3.up);

        // Dirt clumps.
        ParticleSystem clumps = NewSystem("FX_Dirt", groundPoint, up, true);
        var cMain = clumps.main;
        cMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
        cMain.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        cMain.gravityModifier = 1.3f;
        cMain.startColor = new ParticleSystem.MinMaxGradient(dirt, Color.Lerp(dirt, Color.black, 0.3f));
        SetChipSize(cMain, 0.04f, 0.09f, 0.04f, 0.09f, 0.04f, 0.09f);
        RandomRotation(cMain);
        Burst(clumps, 18);
        var cShape = clumps.shape;
        cShape.shapeType = ParticleSystemShapeType.Cone;
        cShape.angle = 35f;
        cShape.radius = radius * 0.5f;
        Tumble(clumps, 6f);
        ShrinkAtEnd(clumps);
        GroundBounce(clumps, groundY);
        Play(clumps);

        // Grass blades.
        ParticleSystem blades = NewSystem("FX_Grass", groundPoint, up, true);
        var bMain = blades.main;
        bMain.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        bMain.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
        bMain.gravityModifier = 0.8f;
        bMain.startColor = new ParticleSystem.MinMaxGradient(grass, Color.Lerp(grass, Color.yellow, 0.25f));
        SetChipSize(bMain, 0.01f, 0.02f, 0.06f, 0.14f, 0.005f, 0.01f);
        RandomRotation(bMain);
        Burst(blades, 20);
        var bShape = blades.shape;
        bShape.shapeType = ParticleSystemShapeType.Cone;
        bShape.angle = 45f;
        bShape.radius = radius * 0.6f;
        var bDrag = blades.limitVelocityOverLifetime;
        bDrag.enabled = true;
        bDrag.drag = 1f;
        Tumble(blades, 7f);
        ShrinkAtEnd(blades);
        GroundBounce(blades, groundY);
        Play(blades);

        // Dust ring spreading out over the grass.
        ParticleSystem ring = NewSystem("FX_SproutDust", groundPoint + Vector3.up * 0.05f, Quaternion.Euler(90f, 0f, 0f), false);
        var rMain = ring.main;
        rMain.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
        rMain.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        rMain.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        rMain.startColor = dust;
        Burst(ring, 18);
        var rShape = ring.shape;
        rShape.shapeType = ParticleSystemShapeType.Circle;
        rShape.radius = radius * 0.4f;
        var rDrag = ring.limitVelocityOverLifetime;
        rDrag.enabled = true;
        rDrag.drag = 2f;
        FadeOut(ring, 1.5f);
        Play(ring);
    }

    /// <summary>
    /// Shakes the main camera.
    /// </summary>
    public static void ShakeCamera(float strength, float duration)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        CameraShaker shaker = cam.GetComponent<CameraShaker>();
        if (shaker == null) shaker = cam.gameObject.AddComponent<CameraShaker>();
        shaker.Shake(strength, duration);
    }

    /// <summary>
    /// Soft, transparent material used for dust and the axe trail.
    /// </summary>
    public static Material SoftMaterial
    {
        get
        {
            if (softMaterial == null)
            {
                softMaterial = new Material(FindShader(
                    "Universal Render Pipeline/Particles/Unlit",
                    "Particles/Standard Unlit",
                    "Sprites/Default"));
                softMaterial.name = "FX_Soft (runtime)";
                softMaterial.mainTexture = SoftDot;
                if (softMaterial.HasProperty("_BaseMap")) softMaterial.SetTexture("_BaseMap", SoftDot);
                MakeTransparent(softMaterial);
            }
            return softMaterial;
        }
    }

    // ---------------------------------------
    // HELPERS
    // ---------------------------------------

    static Material SolidMaterial
    {
        get
        {
            if (solidMaterial == null)
            {
                solidMaterial = new Material(FindShader(
                    "Universal Render Pipeline/Particles/Simple Lit",
                    "Universal Render Pipeline/Particles/Unlit",
                    "Particles/Standard Surface",
                    "Sprites/Default"));
                solidMaterial.name = "FX_Solid (runtime)";
            }
            return solidMaterial;
        }
    }

    static Texture2D SoftDot
    {
        get
        {
            if (softDot == null)
            {
                const int size = 64;
                softDot = new Texture2D(size, size, TextureFormat.RGBA32, false);
                softDot.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                        float a = Mathf.SmoothStep(1f, 0f, d);
                        softDot.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                softDot.Apply();
            }
            return softDot;
        }
    }

    static Mesh CubeMesh
    {
        get
        {
            if (cubeMesh == null)
            {
                cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            }
            return cubeMesh;
        }
    }

    static Shader FindShader(params string[] names)
    {
        foreach (string n in names)
        {
            Shader s = Shader.Find(n);
            if (s != null) return s;
        }
        return Shader.Find("Hidden/InternalErrorShader");
    }

    static void MakeTransparent(Material m)
    {
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    // Creates a stopped, inactive particle system so it can be set up safely.
    static ParticleSystem NewSystem(string name, Vector3 position, Quaternion rotation, bool solid)
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);
        go.transform.SetPositionAndRotation(position, rotation);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = true;
        main.duration = 0.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        if (solid)
        {
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = CubeMesh;
            r.sharedMaterial = SolidMaterial;
            r.alignment = ParticleSystemRenderSpace.World;
        }
        else
        {
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = SoftMaterial;
            r.sortingFudge = 10f;
        }
        r.shadowCastingMode = ShadowCastingMode.Off;

        return ps;
    }

    static void Play(ParticleSystem ps)
    {
        ps.gameObject.SetActive(true);
        ps.Play(true);
    }

    static void Burst(ParticleSystem ps, int count)
    {
        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
    }

    static void SetChipSize(ParticleSystem.MainModule main,
        float xMin, float xMax, float yMin, float yMax, float zMin, float zMax)
    {
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(xMin, xMax);
        main.startSizeY = new ParticleSystem.MinMaxCurve(yMin, yMax);
        main.startSizeZ = new ParticleSystem.MinMaxCurve(zMin, zMax);
    }

    static void RandomRotation(ParticleSystem.MainModule main)
    {
        main.startRotation3D = true;
        var full = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationX = full;
        main.startRotationY = full;
        main.startRotationZ = full;
    }

    static void Tumble(ParticleSystem ps, float speed)
    {
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.separateAxes = true;
        rot.x = new ParticleSystem.MinMaxCurve(-speed, speed);
        rot.y = new ParticleSystem.MinMaxCurve(-speed, speed);
        rot.z = new ParticleSystem.MinMaxCurve(-speed, speed);
    }

    static void ShrinkAtEnd(ParticleSystem ps)
    {
        var curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f));
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    static void FadeOut(ParticleSystem ps, float growTo)
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = gradient;

        if (!ps.sizeOverLifetime.enabled)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, growTo));
        }
    }

    // Lets particles land and bounce on the ground instead of falling through it.
    static void GroundBounce(ParticleSystem ps, float groundY)
    {
        GameObject plane = new GameObject("Ground");
        plane.transform.SetParent(ps.transform, false);
        plane.transform.SetPositionAndRotation(new Vector3(ps.transform.position.x, groundY, ps.transform.position.z), Quaternion.identity);

        var collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.Planes;
        collision.SetPlane(0, plane.transform);
        collision.bounce = 0.3f;
        collision.dampen = 0.5f;
        collision.lifetimeLoss = 0f;
    }

    static Vector3 Flatten(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.zero;
    }
}
