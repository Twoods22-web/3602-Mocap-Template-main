using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A chunky cartoon wooden sign drawn as vector shapes:
/// dark outline, thick bottom edge, wood grain, nails
/// and an optional rainbow trim along the bottom.
///
/// Use it like an Image: add it to a RectTransform and size the rect.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class WoodPlank : MaskableGraphic
{
    [Tooltip("Thickness of the dark outline.")]
    public float outlineWidth = 6f;

    [Tooltip("Corner roundness.")]
    public float cornerRadius = 18f;

    [Tooltip("Height of the darker bottom edge that makes the sign look thick.")]
    public float lipHeight = 9f;

    [Tooltip("How far the drop shadow sits below the sign.")]
    public float shadowOffset = 7f;

    public bool nails = true;

    [Tooltip("Draws a pride rainbow stripe along the bottom of the sign.")]
    public bool rainbowTrim = true;

    [Tooltip("Changes the grain pattern.")]
    public int seed = 1;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (r.width < 4f || r.height < 4f) return;

        float t = Mathf.Min(outlineWidth, r.height * 0.15f);
        float radius = Mathf.Min(cornerRadius, r.height * 0.5f);
        float lip = Mathf.Min(lipHeight, r.height * 0.2f);

        // Drop shadow
        Rect shadow = r;
        shadow.y -= shadowOffset;
        WoodTheme.Fill(vh, WoodTheme.RoundRect(shadow, radius), Tint(WoodTheme.Shadow));

        // Outline
        WoodTheme.Fill(vh, WoodTheme.RoundRect(r, radius), Tint(WoodTheme.Outline));

        // Bottom edge
        Rect inner = Inset(r, t);
        float innerRadius = Mathf.Max(0f, radius - t);
        WoodTheme.Fill(vh, WoodTheme.RoundRect(inner, innerRadius), Tint(WoodTheme.PlankLip));

        // Rainbow trim, sitting in the bottom edge
        if (rainbowTrim && inner.height > 18f)
        {
            float trimH = Mathf.Min(lip + 4f, inner.height * 0.25f);
            float x0 = inner.xMin + innerRadius * 0.6f;
            float x1 = inner.xMax - innerRadius * 0.6f;
            float stripe = trimH / WoodTheme.Pride.Length;
            for (int i = 0; i < WoodTheme.Pride.Length; i++)
            {
                float y = inner.yMin + trimH - (i + 1) * stripe;
                WoodTheme.Rect(vh, new Rect(x0, y, x1 - x0, stripe + 0.5f), Tint(WoodTheme.Pride[i]));
            }
            lip = trimH;
        }

        // Front face
        Rect face = new Rect(inner.x, inner.y + lip, inner.width, inner.height - lip);
        WoodTheme.Fill(vh, WoodTheme.RoundRect(face, innerRadius), Tint(WoodTheme.PlankFace));

        // Shine along the top
        float hlH = Mathf.Clamp(face.height * 0.12f, 3f, 9f);
        Rect hl = new Rect(face.xMin + innerRadius * 0.7f + 4f, face.yMax - hlH - 4f,
                           face.width - innerRadius * 1.4f - 8f, hlH);
        if (hl.width > 4f)
            WoodTheme.Fill(vh, WoodTheme.RoundRect(hl, hlH * 0.5f, 4), Tint(WoodTheme.PlankHighlight));

        DrawGrain(vh, face, innerRadius);

        if (nails && face.width > 80f)
        {
            float nr = Mathf.Clamp(face.height * 0.08f, 3f, 6f);
            float inset = Mathf.Max(innerRadius * 0.6f, nr * 2.5f);
            DrawNail(vh, new Vector2(face.xMin + inset, face.center.y), nr);
            DrawNail(vh, new Vector2(face.xMax - inset, face.center.y), nr);
        }
    }

    void DrawGrain(VertexHelper vh, Rect face, float radius)
    {
        System.Random rng = new System.Random(seed * 7919);
        int lines = Mathf.Clamp(Mathf.RoundToInt(face.height / 20f), 1, 6);
        float margin = radius * 0.5f + 10f;
        float x0 = face.xMin + margin;
        float x1 = face.xMax - margin;
        if (x1 - x0 < 20f) return;

        float width = Mathf.Clamp(face.height * 0.04f, 2f, 3.5f);
        Color32 c = Tint(WoodTheme.PlankGrain);

        for (int i = 0; i < lines; i++)
        {
            float y = face.yMin + face.height * (i + 0.5f) / lines + (float)(rng.NextDouble() - 0.5) * 6f;
            float a = Mathf.Lerp(x0, x1, (float)rng.NextDouble() * 0.35f);
            float b = Mathf.Lerp(x0, x1, 0.65f + (float)rng.NextDouble() * 0.35f);
            float phase = (float)rng.NextDouble() * 6f;

            var pts = new List<Vector2>();
            for (int k = 0; k <= 16; k++)
            {
                float x = Mathf.Lerp(a, b, k / 16f);
                pts.Add(new Vector2(x, y + Mathf.Sin(x * 0.03f + phase) * 2.5f));
            }
            WoodTheme.Line(vh, pts, width, c);
        }
    }

    void DrawNail(VertexHelper vh, Vector2 p, float r)
    {
        WoodTheme.Fill(vh, WoodTheme.Circle(p, r + 2f, 16), Tint(WoodTheme.Outline));
        WoodTheme.Fill(vh, WoodTheme.Circle(p, r, 16), Tint(WoodTheme.Nail));
        WoodTheme.Fill(vh, WoodTheme.Circle(p + new Vector2(-r * 0.3f, r * 0.3f), r * 0.35f, 10), Tint(WoodTheme.NailShine));
    }

    Color32 Tint(Color32 c)
    {
        return (Color)c * color;
    }

    static Rect Inset(Rect r, float t)
    {
        return new Rect(r.x + t, r.y + t, r.width - t * 2f, r.height - t * 2f);
    }
}
