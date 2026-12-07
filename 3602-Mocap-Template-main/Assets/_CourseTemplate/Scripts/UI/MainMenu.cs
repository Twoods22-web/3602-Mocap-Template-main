using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds the main menu when the scene starts: a plain background,
/// the game title and a wooden PLAY button.
/// Clicking PLAY (or pressing Enter / Space) runs the log transition
/// into the game scene.
///
/// Put this on one GameObject in the MainMenu scene.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("Scene to load when PLAY is pressed. Must be in the Build Profile scene list.")]
    public string gameScene = "MorningWoodREAL";

    public string title = "MORNING WOOD";

    [Tooltip("Plain background colour (no art).")]
    public Color backgroundColor = new Color32(0x24, 0x3B, 0x2A, 0xFF);

    void Start()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
        }

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        BuildMenu();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            Play();
        }
    }

    public void Play()
    {
        LogTransition.LoadScene(gameScene);
    }

    void BuildMenu()
    {
        GameObject canvasObject = new GameObject("Menu Canvas", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        // Title, one pride colour per letter
        TextMeshProUGUI titleText = WoodTheme.MakeText(canvasObject.transform, "Title", WoodTheme.RainbowLetters(title), 170f);
        WoodTheme.StyleText(titleText, 0.3f, false);
        RectTransform trt = titleText.rectTransform;
        trt.anchoredPosition = new Vector2(0f, 190f);
        trt.sizeDelta = new Vector2(1800f, 240f);
        trt.localEulerAngles = new Vector3(0f, 0f, 3f);

        // Play button
        GameObject buttonObject = new GameObject("PlayButton", typeof(RectTransform));
        buttonObject.transform.SetParent(canvasObject.transform, false);
        RectTransform brt = (RectTransform)buttonObject.transform;
        brt.anchoredPosition = new Vector2(0f, -150f);
        brt.sizeDelta = new Vector2(520f, 190f);

        WoodPlank plank = buttonObject.AddComponent<WoodPlank>();
        plank.outlineWidth = 9f;
        plank.cornerRadius = 34f;
        plank.lipHeight = 16f;
        plank.shadowOffset = 12f;
        plank.seed = 3;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = plank;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(Play);
        buttonObject.AddComponent<WoodButton>();

        TextMeshProUGUI label = WoodTheme.MakeText(buttonObject.transform, "Label", "PLAY", 110f);
        WoodTheme.StyleText(label, 0.32f);
        RectTransform lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(0f, 24f);
        lrt.offsetMax = Vector2.zero;
    }
}
