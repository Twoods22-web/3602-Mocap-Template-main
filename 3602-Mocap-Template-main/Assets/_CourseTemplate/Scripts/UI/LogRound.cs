using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The cut end of a log, drawn as vector shapes: bark ring with a stripe
/// of paint, light wood face, growth rings and a crack.
/// Fits itself into the smaller side of its rect.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class LogRound : MaskableGraphic
{
    [Tooltip("Colour of the paint stripe on the bark.")]
    public Color paint = new Color32(0xE8, 0x2A, 0x2A, 0xFF);

    public bool showPaint = true;

    [Tooltip("Changes the rings and crack.")]
    public int seed = 1;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        float R = Mathf.Min(rect.width, rect.height) * 0.5f;
        if (R < 2f) return;

        Vector2 c = rect.center;
        System.Random rng = new System.Random(seed * 104729);
        float phase = (float)rng.NextDouble() * 10f;

        float outline = Mathf.Max(2f, R * 0.07f);
        float barkR = R - outline;
        float faceR = R * 0.74f;

        // Outline and bark
        WoodTheme.Fill(vh, WoodTheme.Circle(c, R, 48, 0.012f, phase), Tint(WoodTheme.Outline));
        WoodTheme.Fill(vh, WoodTheme.Circle(c, barkR, 48, 0.012f, phase), Tint(WoodTheme.Bark));

        // Paint stripe in the bark (a forestry paint mark, in pride colours)
        if (showPaint)
        {
            float paintR = Mathf.Lerp(faceR, barkR, 0.55f);
            WoodTheme.Line(vh, WoodTheme.Circle(c, paintR, 48), (barkR - faceR) * 0.55f, Tint(paint), true);
        }

        // Bark texture ticks
        int ticks = 10;
        for (int i = 0; i < ticks; i++)
        {
            float a = Mathf.PI * 2f * (i + (float)rng.NextDouble() * 0.5f) / ticks;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var tick = new List<Vector2> { c + dir * (barkR - outline * 0.2f), c + dir * (barkR - (barkR - faceR) * 0.3f) };
            WoodTheme.Line(vh, tick, outline * 0.6f, Tint(WoodTheme.BarkDark));
        }

        // Face outline and face
        WoodTheme.Fill(vh, WoodTheme.Circle(c, faceR + outline * 0.6f, 44, 0.02f, phase), Tint(WoodTheme.Outline));
        WoodTheme.Fill(vh, WoodTheme.Circle(c, faceR, 44, 0.02f, phase), Tint(WoodTheme.Sapwood));

        // Growth rings, slightly off centre like real wood
        Vector2 heart = c + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * faceR * 0.15f;
        float ringW = Mathf.Max(1.5f, R * 0.04f);
        for (int k = 1; k <= 3; k++)
        {
            float rr = faceR * (1f - k * 0.24f);
            WoodTheme.Line(vh, WoodTheme.Circle(heart, rr, 36, 0.03f, phase + k), ringW, Tint(WoodTheme.Ring), true);
        }
        WoodTheme.Fill(vh, WoodTheme.Circle(heart, faceR * 0.07f, 12), Tint(WoodTheme.Ring));

        // Crack from the heart outwards
        float ca = (float)rng.NextDouble() * Mathf.PI * 2f;
        var crack = new List<Vector2>();
        for (int k = 0; k <= 4; k++)
        {
            float d = faceR * 0.85f * k / 4f;
            float jag = (k % 2 == 0 ? 1f : -1f) * faceR * 0.05f * (k > 0 ? 1f : 0f);
            Vector2 dir = new Vector2(Mathf.Cos(ca), Mathf.Sin(ca));
            Vector2 side = new Vector2(-dir.y, dir.x);
            crack.Add(heart + dir * d + side * jag);
        }
        WoodTheme.Line(vh, crack, ringW * 1.6f, Tint(WoodTheme.Crack), false, true);

        // Cartoon shine
        Vector2 shine = c + new Vector2(-0.38f, 0.42f) * faceR;
        WoodTheme.Fill(vh, WoodTheme.Circle(shine, faceR * 0.11f, 12), Tint(new Color32(0xFF, 0xF4, 0xDC, 0xD0)));
    }

    Color32 Tint(Color32 c)
    {
        return (Color)c * color;
    }

    Color32 Tint(Color c)
    {
        return c * color;
    }
}
