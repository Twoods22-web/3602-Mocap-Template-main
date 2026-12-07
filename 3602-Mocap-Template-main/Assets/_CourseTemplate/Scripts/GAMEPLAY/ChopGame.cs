using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the tree chopping game.
///
/// - Turns the trees in the scene into ChoppableTrees.
/// - Grows new trees out of the grass inside the play area,
///   replacing every tree that gets chopped down.
/// - Stops growing trees when the GameManager timer runs out.
///
/// Put this on one GameObject in the scene (ChopGame).
/// The score and timer still come from GameManager.
/// </summary>
public class ChopGame : MonoBehaviour
{
    public static ChopGame instance;

    [Header("Trees")]

    [Tooltip("Tree prefabs to grow. Leave empty to copy the trees already in the scene.")]
    public List<GameObject> treePrefabs = new List<GameObject>();

    [Tooltip("Scene objects whose name starts with this become choppable trees.")]
    public string sceneTreeName = "Pine_Tree";

    [Tooltip("How many trees are standing at the start of the round.")]
    public int startingTrees = 5;

    [Tooltip("The most trees that can be standing at once.")]
    public int maxTrees = 7;

    [Tooltip("Seconds after a tree is chopped before a new one grows.")]
    public float respawnDelay = 0.75f;

    [Tooltip("Every this many seconds an extra tree grows, up to Max Trees.")]
    public float extraTreeInterval = 4f;

    [Tooltip("How long a new tree takes to grow out of the ground.")]
    public float growDuration = 0.8f;

    [Tooltip("Random size range for new trees (1 = same as the original).")]
    public Vector2 scaleRange = new Vector2(0.85f, 1.15f);

    [Header("Spawn Area")]

    [Tooltip("Centre of the area where trees can grow. Select this object to see it in the Scene view.")]
    public Vector3 spawnAreaCenter = Vector3.zero;

    [Tooltip("Width (X) and depth (Z) of the area where trees can grow.")]
    public Vector2 spawnAreaSize = new Vector2(7.4f, 3.4f);

    [Tooltip("New trees keep at least this far from other trees.")]
    public float minTreeSpacing = 1.1f;

    [Tooltip("New trees never grow closer than this to the axe.")]
    public float minDistanceFromAxe = 1.2f;

    [Header("Swing")]

    [Tooltip("In Motion Capture mode the axe has to be moving at least this fast (m/s) to chop. Keyboard mode only needs SPACE.")]
    public float minSwingSpeed = 1.5f;

    [Header("Effects")]
    public Color woodColor = new Color(0.82f, 0.66f, 0.42f);
    public Color barkColor = new Color(0.36f, 0.24f, 0.14f);
    public Color leafColor = new Color(0.22f, 0.45f, 0.2f);
    public Color grassColor = new Color(0.36f, 0.62f, 0.25f);
    public Color dustColor = new Color(0.55f, 0.48f, 0.36f, 0.5f);
    public bool cameraShake = true;

    [Header("Sounds (optional)")]

    [Tooltip("Played on every axe hit. If empty, the AudioManager score sound is used.")]
    public AudioClip chopClip;
    public AudioClip fallClip;
    public AudioClip sproutClip;

    [Range(0f, 1f)]
    public float volume = 0.8f;

    [Header("Template")]

    [Tooltip("Hide the example ScoreZone and DangerZone from the template.")]
    public bool hideExampleZones = true;

    private readonly List<ChoppableTree> trees = new List<ChoppableTree>();
    private readonly List<GameObject> templates = new List<GameObject>();
    private InputManager inputManager;
    private Transform axe;
    private AudioSource audioSource;
    private int pendingSpawns;
    private float extraTimer;
    private float retryTimer;
    private bool roundOverHandled;
    private bool startingTreesGrown;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (hideExampleZones)
        {
            foreach (ScoreZone zone in FindObjectsByType<ScoreZone>(FindObjectsSortMode.None))
                zone.gameObject.SetActive(false);
            foreach (DangerZone zone in FindObjectsByType<DangerZone>(FindObjectsSortMode.None))
                zone.gameObject.SetActive(false);
        }

        inputManager = FindFirstObjectByType<InputManager>();

        TrackedPropController prop = FindFirstObjectByType<TrackedPropController>();
        if (prop != null)
        {
            axe = prop.transform;
            if (prop.GetComponent<AxeSwing>() == null)
            {
                prop.gameObject.AddComponent<AxeSwing>();
            }
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        List<GameObject> sceneTrees = FindSceneTrees();
        BuildTemplates(sceneTrees);

        foreach (GameObject treeObject in sceneTrees)
        {
            ChoppableTree tree = treeObject.GetComponent<ChoppableTree>();
            if (tree == null) tree = treeObject.AddComponent<ChoppableTree>();
            tree.Init(this, false);
            trees.Add(tree);
        }

        if (templates.Count == 0)
        {
            Debug.LogWarning("ChopGame: no trees found. Add a tree prefab to Tree Prefabs, " +
                             "or name scene trees starting with \"" + sceneTreeName + "\".");
        }

        StartCoroutine(GrowStartingTrees());
    }

    void Update()
    {
        trees.RemoveAll(t => t == null);

        if (!GameRunning())
        {
            if (!roundOverHandled)
            {
                roundOverHandled = true;
                StopAllCoroutines();
                pendingSpawns = 0;
            }
            return;
        }

        if (!startingTreesGrown) return;

        int standing = StandingCount() + pendingSpawns;

        // Keep at least the starting number of trees up.
        retryTimer -= Time.deltaTime;
        if (standing < startingTrees && retryTimer <= 0f)
        {
            if (!SpawnTree()) retryTimer = 0.5f;
        }

        // Slowly add extra trees, up to the maximum.
        extraTimer += Time.deltaTime;
        if (extraTimer >= extraTreeInterval)
        {
            extraTimer = 0f;
            if (standing < maxTrees) SpawnTree();
        }
    }

    // ---------------------------------------
    // CALLED BY TREES
    // ---------------------------------------

    public void OnTreeChopped(ChoppableTree tree)
    {
        if (GameRunning())
        {
            StartCoroutine(RespawnAfterDelay());
        }
    }

    public void OnTreeRemoved(ChoppableTree tree)
    {
        trees.Remove(tree);
    }

    /// <summary>
    /// True when using the real tracked axe, where a proper swing is needed.
    /// </summary>
    public bool SwingRequired()
    {
        return inputManager != null && inputManager.currentMode == InputManager.InputMode.MocapLive;
    }

    public void PlayChopSound()
    {
        if (chopClip != null) audioSource.PlayOneShot(chopClip, volume);
        else if (AudioManager.instance != null) AudioManager.instance.PlayScoreSound();
    }

    public void PlayFallSound()
    {
        if (fallClip != null) audioSource.PlayOneShot(fallClip, volume);
    }

    // ---------------------------------------
    // SPAWNING
    // ---------------------------------------

    IEnumerator GrowStartingTrees()
    {
        yield return null;
        int needed = startingTrees - StandingCount();
        for (int i = 0; i < needed; i++)
        {
            SpawnTree();
            yield return new WaitForSeconds(0.15f);
        }
        startingTreesGrown = true;
    }

    IEnumerator RespawnAfterDelay()
    {
        pendingSpawns++;
        yield return new WaitForSeconds(respawnDelay);
        pendingSpawns--;

        if (GameRunning() && StandingCount() < maxTrees)
        {
            SpawnTree();
        }
    }

    bool SpawnTree()
    {
        if (templates.Count == 0) return false;
        if (!TryFindSpot(out Vector3 position)) return false;

        GameObject template = templates[Random.Range(0, templates.Count)];
        Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * template.transform.rotation;

        GameObject treeObject = Instantiate(template, position, rotation);
        treeObject.name = template.name.Replace(" (Template)", "");
        treeObject.transform.localScale = template.transform.localScale * Random.Range(scaleRange.x, scaleRange.y);
        treeObject.SetActive(true);

        ChoppableTree tree = treeObject.GetComponent<ChoppableTree>();
        if (tree == null) tree = treeObject.AddComponent<ChoppableTree>();
        tree.Init(this, true);
        trees.Add(tree);

        if (sproutClip != null) audioSource.PlayOneShot(sproutClip, volume);
        return true;
    }

    bool TryFindSpot(out Vector3 position)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            Vector3 p = spawnAreaCenter + new Vector3(
                Random.Range(-0.5f, 0.5f) * spawnAreaSize.x,
                0f,
                Random.Range(-0.5f, 0.5f) * spawnAreaSize.y);

            if (axe != null)
            {
                Vector3 toAxe = axe.position - p;
                toAxe.y = 0f;
                if (toAxe.magnitude < minDistanceFromAxe) continue;
            }

            bool clear = true;
            foreach (ChoppableTree tree in trees)
            {
                if (tree != null && tree.FlatDistanceTo(p) < minTreeSpacing)
                {
                    clear = false;
                    break;
                }
            }
            if (!clear) continue;

            p.y = GroundHeight(p);
            position = p;
            return true;
        }

        position = Vector3.zero;
        return false;
    }

    // Finds the top of the floor below a point.
    float GroundHeight(Vector3 p)
    {
        RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<TrackedPropController>() != null) continue;
            if (hit.point.y > best) best = hit.point.y;
        }
        return float.IsNegativeInfinity(best) ? spawnAreaCenter.y : best;
    }

    // ---------------------------------------
    // SETUP
    // ---------------------------------------

    List<GameObject> FindSceneTrees()
    {
        List<GameObject> found = new List<GameObject>();

        foreach (ChoppableTree tree in FindObjectsByType<ChoppableTree>(FindObjectsSortMode.None))
        {
            found.Add(tree.gameObject);
        }

        if (!string.IsNullOrEmpty(sceneTreeName))
        {
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith(sceneTreeName)) continue;
                // Only the top of each tree, not its child parts.
                if (t.parent != null && t.parent.name.StartsWith(sceneTreeName)) continue;
                if (found.Contains(t.gameObject)) continue;
                found.Add(t.gameObject);
            }
        }

        return found;
    }

    void BuildTemplates(List<GameObject> sceneTrees)
    {
        foreach (GameObject prefab in treePrefabs)
        {
            if (prefab != null) templates.Add(prefab);
        }

        if (templates.Count > 0 || sceneTrees.Count == 0) return;

        // Keep a hidden copy of a scene tree to grow new ones from.
        GameObject holder = new GameObject("Tree Templates");
        holder.SetActive(false);
        holder.transform.SetParent(transform, false);

        GameObject copy = Instantiate(sceneTrees[0], holder.transform);
        copy.name = sceneTrees[0].name + " (Template)";
        copy.transform.localPosition = Vector3.zero;
        copy.transform.rotation = sceneTrees[0].transform.rotation;
        copy.transform.localScale = sceneTrees[0].transform.lossyScale;
        templates.Add(copy);
    }

    int StandingCount()
    {
        int count = 0;
        foreach (ChoppableTree tree in trees)
        {
            if (tree != null && !tree.IsChopped) count++;
        }
        return count;
    }

    bool GameRunning()
    {
        return GameManager.instance == null || GameManager.instance.gameRunning;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.3f, 0.8f);
        Gizmos.DrawWireCube(spawnAreaCenter, new Vector3(spawnAreaSize.x, 0.05f, spawnAreaSize.y));
    }
}
