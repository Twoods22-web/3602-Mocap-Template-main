using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Scene transition: logs drop in and stack up row by row until they cover
/// the screen, the next scene loads behind them, then the pile tumbles away.
/// Each row's bark is painted a pride colour, so the full pile is a pride flag.
///
/// Usage: LogTransition.LoadScene("MorningWoodREAL");
/// </summary>
public class LogTransition : MonoBehaviour
{
    public static bool Busy { get; private set; }

    [Tooltip("How many logs tall the pile is.")]
    public float logsTall = 6f;
    public float fallTime = 0.38f;
    public float rowDelay = 0.075f;
    public float holdTime = 0.2f;

    class Log
    {
        public RectTransform rt;
        public Vector2 start, target;
        public float delay, spin;
        public Vector2 velocity;
        public float angularVelocity;
        public int row;
    }

    readonly List<Log> logs = new List<Log>();
    RectTransform root;
    string sceneName;

    public static void LoadScene(string sceneName)
    {
        if (Busy) return;
        Busy = true;

        GameObject go = new GameObject("Log Transition", typeof(RectTransform));
        DontDestroyOnLoad(go);
        LogTransition t = go.AddComponent<LogTransition>();
        t.sceneName = sceneName;
    }

    void Start()
    {
        StartCoroutine(Run());
    }

    void OnDestroy()
    {
        Busy = false;
    }

    IEnumerator Run()
    {
        BuildCanvas();
        BuildPile();

        // ---- Stack in ----
        float time = 0f;
        float end = 0f;
        foreach (Log log in logs) end = Mathf.Max(end, log.delay + fallTime + 0.18f);

        while (time < end)
        {
            time += Time.unscaledDeltaTime;
            foreach (Log log in logs) AnimateIn(log, time);
            yield return null;
        }

        // ---- Load the scene behind the pile ----
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError("LogTransition: scene \"" + sceneName + "\" could not be loaded. Is it in the Build Profile scene list?");
        }
        else
        {
            while (!op.isDone) yield return null;
        }

        float hold = 0f;
        while (hold < holdTime)
        {
            hold += Time.unscaledDeltaTime;
            yield return null;
        }

        // ---- Tumble away, top rows first ----
        int topRow = 0;
        foreach (Log log in logs) topRow = Mathf.Max(topRow, log.row);
        foreach (Log log in logs)
        {
            log.delay = (topRow - log.row) * 0.035f + Random.Range(0f, 0.06f);
            log.velocity = new Vector2(log.target.x * Random.Range(0.4f, 0.9f) + Random.Range(-250f, 250f),
                                       Random.Range(150f, 650f));
            log.angularVelocity = Random.Range(-540f, 540f);
        }

        float bottom = -Screen.height * 0.5f - Screen.height * 0.2f;
        time = 0f;
        bool anyVisible = true;
        while (anyVisible)
        {
            float dt = Time.unscaledDeltaTime;
            time += dt;
            anyVisible = false;
            foreach (Log log in logs)
            {
                if (time >= log.delay)
                {
                    log.velocity.y -= 4200f * dt;
                    log.rt.anchoredPosition += log.velocity * dt;
                    log.rt.localEulerAngles += new Vector3(0f, 0f, log.angularVelocity * dt);
                }
                if (log.rt.anchoredPosition.y > bottom) anyVisible = true;
            }
            // Stop blocking clicks once the pile is mostly gone.
            if (time > 0.4f && blocker != null) blocker.raycastTarget = false;
            yield return null;
        }

        Destroy(gameObject);
    }

    Image blocker;

    void BuildCanvas()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        gameObject.AddComponent<GraphicRaycaster>();

        root = GetComponent<RectTransform>();

        // Invisible full-screen blocker so nothing gets clicked mid-transition.
        GameObject b = new GameObject("Blocker", typeof(RectTransform));
        b.transform.SetParent(transform, false);
        RectTransform brt = (RectTransform)b.transform;
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = brt.offsetMax = Vector2.zero;
        blocker = b.AddComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0f);
    }

    void BuildPile()
    {
        float W = Screen.width;
        float H = Screen.height;

        // Hex packing; logs are a bit bigger than the spacing so no gaps show.
        float spacing = H / logsTall;
        float rowStep = spacing * 0.866f;
        float size = spacing * 1.17f;

        int rows = Mathf.CeilToInt(H / rowStep) + 1;
        int bands = WoodTheme.Pride.Length;

        for (int row = 0; row < rows; row++)
        {
            float y = -H * 0.5f + spacing * 0.35f + row * rowStep;
            float offset = (row % 2 == 0) ? 0f : spacing * 0.5f;

            // Top row is red, bottom row is purple.
            int band = Mathf.Clamp(Mathf.FloorToInt((rows - 1 - row) * (float)bands / rows), 0, bands - 1);
            Color paint = WoodTheme.Pride[band];

            for (float x = -W * 0.5f - spacing + offset; x < W * 0.5f + spacing; x += spacing)
            {
                GameObject go = new GameObject("Log", typeof(RectTransform));
                go.transform.SetParent(root, false);
                RectTransform rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);

                LogRound round = go.AddComponent<LogRound>();
                round.raycastTarget = false;
                round.paint = paint;
                round.seed = Random.Range(1, 100000);

                Log log = new Log
                {
                    rt = rt,
                    row = row,
                    target = new Vector2(x + Random.Range(-2f, 2f), y),
                    delay = row * rowDelay + Random.Range(0f, 0.1f) + Mathf.Abs(x) / W * 0.06f,
                    spin = Random.Range(-160f, 160f),
                };
                log.start = new Vector2(log.target.x + Random.Range(-spacing, spacing) * 0.3f,
                                        H * 0.5f + size + Random.Range(0f, H * 0.25f));
                rt.anchoredPosition = log.start;
                rt.localScale = Vector3.zero;
                logs.Add(log);
            }
        }
    }

    void AnimateIn(Log log, float time)
    {
        float t = (time - log.delay) / fallTime;
        if (t < 0f)
        {
            log.rt.localScale = Vector3.zero;
            return;
        }

        if (t < 1f)
        {
            // Falling: speeds up like gravity, rolls into place.
            float e = t * t;
            log.rt.anchoredPosition = Vector2.LerpUnclamped(log.start, log.target, e);
            log.rt.localEulerAngles = new Vector3(0f, 0f, log.spin * (1f - e));
            log.rt.localScale = Vector3.one;
            return;
        }

        // Landed: small bounce with a squash.
        float u = Mathf.Clamp01((t - 1f) * fallTime / 0.18f);
        float bounce = Mathf.Sin(u * Mathf.PI) * (1f - u);
        float squash = Mathf.Sin(u * Mathf.PI * 2f) * (1f - u) * 0.12f;
        log.rt.anchoredPosition = log.target + new Vector2(0f, bounce * log.rt.sizeDelta.y * 0.06f);
        log.rt.localEulerAngles = Vector3.zero;
        log.rt.localScale = new Vector3(1f + squash, 1f - squash, 1f);
    }
}
