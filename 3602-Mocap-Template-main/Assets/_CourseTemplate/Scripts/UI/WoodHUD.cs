using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UI = UnityEngine.UI;

/// <summary>
/// Gives the in-game HUD its lumberjack look: every HUD text from the
/// UIManager sits on a wooden sign with a rainbow trim, the text gets the
/// chunky outlined style, and the score sign gets a little log icon.
///
/// It adds itself to any scene that has a UIManager, so nothing needs
/// to be set up by hand. ESC goes back to the main menu.
/// </summary>
[DefaultExecutionOrder(100)]
public class WoodHUD : MonoBehaviour
{
    public string menuScene = "MainMenu";

    class Sign
    {
        public TMP_Text text;
        public RectTransform plank;
        public string lastText;
        public float padX, padY, extraLeft;
    }

    readonly List<Sign> signs = new List<Sign>();
    UIManager ui;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AddToScene();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AddToScene();
    }

    static void AddToScene()
    {
        foreach (UIManager manager in FindObjectsByType<UIManager>(FindObjectsSortMode.None))
        {
            if (manager.GetComponent<WoodHUD>() == null) manager.gameObject.AddComponent<WoodHUD>();
        }
    }

    void Start()
    {
        ui = GetComponent<UIManager>();
        if (ui == null) return;

        AddSign(ui.scoreText, true, true);
        AddSign(ui.timerText, true, false);
        AddSign(ui.instructionsText, true, false);
        AddSign(ui.propStateText, false, false);
        AddSign(ui.inputModeText, false, false);
        AddSign(ui.resetText, false, false);
    }

    void AddSign(TMP_Text text, bool big, bool logIcon)
    {
        if (text == null) return;

        WoodTheme.StyleText(text, big ? 0.3f : 0.24f);

        RectTransform parent = text.rectTransform.parent as RectTransform;
        if (parent == null) return;

        GameObject go = new GameObject(text.name + " Sign", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(text.transform.GetSiblingIndex());

        // Don't disturb any layout group the text is in.
        go.AddComponent<UI.LayoutElement>().ignoreLayout = true;

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        WoodPlank plank = go.AddComponent<WoodPlank>();
        plank.raycastTarget = false;
        plank.seed = signs.Count + 1;
        plank.rainbowTrim = big;
        if (!big)
        {
            plank.outlineWidth = 4f;
            plank.cornerRadius = 12f;
            plank.lipHeight = 6f;
            plank.shadowOffset = 5f;
            plank.nails = false;
        }

        if (logIcon)
        {
            GameObject icon = new GameObject("Log Icon", typeof(RectTransform));
            icon.transform.SetParent(go.transform, false);
            RectTransform irt = (RectTransform)icon.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0.5f, 0.5f);
            LogRound round = icon.AddComponent<LogRound>();
            round.raycastTarget = false;
            round.paint = WoodTheme.Pride[5];
            round.seed = 7;
        }

        float size = text.fontSize;
        signs.Add(new Sign
        {
            text = text,
            plank = rt,
            padX = size * 0.7f,
            padY = size * 0.4f,
            extraLeft = logIcon ? size * 1.6f : 0f,
        });
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && Application.CanStreamedLevelBeLoaded(menuScene))
        {
            LogTransition.LoadScene(menuScene);
        }
    }

    void LateUpdate()
    {
        if (ui == null) return;

        // Lumberjack wording for the end of the round (UIManager sets the text in Update).
        bool roundOver = GameManager.instance != null && !GameManager.instance.gameRunning;
        if (roundOver)
        {
            if (ui.instructionsText != null) ui.instructionsText.text = "TIME'S UP!";
            if (ui.resetText != null && Application.CanStreamedLevelBeLoaded(menuScene))
                ui.resetText.text = "R: Chop Again   |   ESC: Main Menu";
        }

        foreach (Sign sign in signs) FitSign(sign);
    }

    void FitSign(Sign sign)
    {
        if (sign.text == null || sign.plank == null) return;

        bool show = sign.text.isActiveAndEnabled && !string.IsNullOrEmpty(sign.text.text);
        if (sign.plank.gameObject.activeSelf != show) sign.plank.gameObject.SetActive(show);
        if (!show) return;

        // Make sure the bounds match the text set this frame.
        if (sign.lastText != sign.text.text)
        {
            sign.text.ForceMeshUpdate();
            sign.lastText = sign.text.text;
        }

        Bounds b = sign.text.textBounds;
        if (b.size.x <= 0f) return;

        RectTransform parent = (RectTransform)sign.plank.parent;
        Vector3 min = parent.InverseTransformPoint(sign.text.rectTransform.TransformPoint(b.min));
        Vector3 max = parent.InverseTransformPoint(sign.text.rectTransform.TransformPoint(b.max));

        Vector2 size = new Vector2(Mathf.Abs(max.x - min.x) + sign.padX * 2f + sign.extraLeft,
                                   Mathf.Abs(max.y - min.y) + sign.padY * 2f);
        Vector3 centre = (min + max) * 0.5f;
        centre.x -= sign.extraLeft * 0.5f;
        // The bottom edge of the sign is thicker, so nudge it down a touch.
        centre.y -= sign.padY * 0.25f;

        sign.plank.localPosition = new Vector3(centre.x, centre.y, 0f);
        sign.plank.sizeDelta = size;

        if (sign.plank.childCount > 0)
        {
            RectTransform icon = (RectTransform)sign.plank.GetChild(0);
            float s = size.y * 1.25f;
            icon.sizeDelta = new Vector2(s, s);
            icon.anchoredPosition = new Vector2(s * 0.4f, 2f);
        }
    }
}
