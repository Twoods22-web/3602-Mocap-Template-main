using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Bouncy feel for a wooden button: gently breathes while idle,
/// grows on hover and squishes when pressed.
/// </summary>
public class WoodButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float idlePulse = 0.025f;
    public float hoverScale = 1.07f;
    public float pressScale = 0.92f;

    bool hovered;
    bool pressed;
    Vector3 current = Vector3.one;

    void Update()
    {
        float target = pressed ? pressScale : hovered ? hoverScale : 1f;
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3f) * idlePulse;

        // Pressing squashes it a bit wider than tall.
        Vector3 goal = pressed
            ? new Vector3(target * 1.04f, target * 0.96f, 1f)
            : new Vector3(target * pulse, target * pulse, 1f);

        current = Vector3.Lerp(current, goal, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        transform.localScale = current;
    }

    public void OnPointerEnter(PointerEventData e) { hovered = true; }
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }
}
