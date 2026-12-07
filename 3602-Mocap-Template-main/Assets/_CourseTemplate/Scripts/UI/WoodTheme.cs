using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Colours, text styling and shape helpers shared by the wooden UI
/// (HUD planks, main menu, log transition).
///
/// Everything is drawn as flat vector shapes straight into the UI mesh,
/// so it stays sharp at any resolution and needs no textures.
/// </summary>
public static class WoodTheme
{
    // ---------------------------------------
    // COLOURS
    // ---------------------------------------

    public static readonly Color32 Outline = new Color32(0x3A, 0x1E, 0x0E, 0xFF);
    public static readonly Color32 Shadow = new Color32(0x1A, 0x0C, 0x04, 0x70);

    public static readonly Color32 PlankFace = new Color32(0xD0, 0x86, 0x45, 0xFF);
    public static readonly Color32 PlankLip = new Color32(0x8E, 0x4E, 0x22, 0xFF);
    public static readonly Color32 PlankHighlight = new Color32(0xF0, 0xB2, 0x6E, 0xFF);
    public static readonly Color32 PlankGrain = new Color32(0xAE, 0x66, 0x30, 0xFF);

    public static readonly Color32 Bark = new Color32(0x6E, 0x40, 0x22, 0xFF);
    public static readonly Color32 BarkDark = new Color32(0x4E, 0x2B, 0x15, 0xFF);
    public static readonly Color32 Sapwood = new Color32(0xF4, 0xCC, 0x8C, 0xFF);
    public static readonly Color32 Ring = new Color32(0xCF, 0x93, 0x55, 0xFF);
    public static readonly Color32 Crack = new Color32(0x8C, 0x55, 0x2E, 0xFF);

    public static readonly Color32 Nail = new Color32(0x5A, 0x5A, 0x66, 0xFF);
    public static readonly Color32 NailShine = new Color32(0xC8, 0xC8, 0xD4, 0xFF);

    public static readonly Color TextTop = new Color32(0xFF, 0xF8, 0xE6, 0xFF);
    public static readonly Color TextBottom = new Color32(0xFF, 0xD3, 0x86, 0xFF);

    // Pride flag, top to bottom.
    public static readonly Color32[] Pride =
    {
        new Color32(0xE8, 0x2A, 0x2A, 0xFF), // red
        new Color32(0xFF, 0x8A, 0x1C, 0xFF), // orange
        new Color32(0xFF, 0xE0, 0x2E, 0xFF), // yellow
        new Color32(0x2E, 0xB8, 0x4B, 0xFF), // green
        new Color32(0x2A, 0x6C, 0xF0, 0xFF), // blue
        new Color32(0x9A, 0x3C, 0xD6, 0xFF), // purple
    };

    public static Color32 Darken(Color32 c, float amount)
    {
        float k = 1f - amount;
        return new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a);
    }

    // ---------------------------------------
    // TEXT
    // ---------------------------------------

    /// <summary>
    /// Chunky cartoon text: bold, cream-to-gold gradient, thick dark outline
    /// and a hard drop shadow.
    /// </summary>
    public static void StyleText(TMP_Text text, float outline = 0.28f, bool gradient = true)
    {
        if (text == null) return;

        text.fontStyle |= FontStyles.Bold;
        text.color = Color.white;

        if (gradient)
        {
            text.enableVertexGradient = true;
            text.colorGradient = new VertexGradient(TextTop, TextTop, TextBottom, TextBottom);
        }

        // fontMaterial gives this text its own material copy.
        Material m = text.fontMaterial;
        m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
        m.SetColor(ShaderUtilities.ID_OutlineColor, (Color)Outline);

        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.1f, 0.04f, 0.01f, 0.85f));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.15f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, outline);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);

        text.UpdateMeshPadding();
    }

    /// <summary>
    /// Colours each letter with the next pride colour.
    /// </summary>
    public static string RainbowLetters(string s)
    {
        var sb = new System.Text.StringBuilder();
        int i = 0;
        foreach (char ch in s)
        {
            if (char.IsWhiteSpace(ch)) { sb.Append(ch); continue; }
            Color32 c = Pride[i % Pride.Length];
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(c)).Append('>').Append(ch).Append("</color>");
            i++;
        }
        return sb.ToString();
    }

    public static TextMeshProUGUI MakeText(Transform parent, string name, string value, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = value;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    // ---------------------------------------
    // SHAPES
    // ---------------------------------------

    static UIVertex Vert(Vector2 p, Color32 c)
    {
        UIVertex v = UIVertex.simpleVert;
        v.position = p;
        v.color = c;
        return v;
    }

    /// <summary>Fills a convex shape as a triangle fan.</summary>
    public static void Fill(VertexHelper vh, List<Vector2> pts, Color32 c)
    {
        if (pts.Count < 3) return;
        Vector2 centre = Vector2.zero;
        foreach (Vector2 p in pts) centre += p;
        centre /= pts.Count;

        int start = vh.currentVertCount;
        vh.AddVert(Vert(centre, c));
        foreach (Vector2 p in pts) vh.AddVert(Vert(p, c));
        for (int i = 0; i < pts.Count; i++)
        {
            vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % pts.Count);
        }
    }

    /// <summary>Draws a thick line through the points.</summary>
    public static void Line(VertexHelper vh, List<Vector2> pts, float width, Color32 c, bool closed = false, bool taper = false)
    {
        int count = closed ? pts.Count : pts.Count - 1;
        for (int i = 0; i < count; i++)
        {
            Vector2 a = pts[i];
            Vector2 b = pts[(i + 1) % pts.Count];
            Vector2 dir = (b - a).normalized;
            Vector2 n = new Vector2(-dir.y, dir.x);

            float wa = width * 0.5f;
            float wb = width * 0.5f;
            if (taper)
            {
                wa *= 1f - (float)i / count;
                wb *= 1f - (float)(i + 1) / count;
            }

            // Stretch each piece a little so the joints don't show gaps.
            Vector2 ext = dir * Mathf.Min(wa, wb) * 0.5f;
            int s = vh.currentVertCount;
            vh.AddVert(Vert(a - ext + n * wa, c));
            vh.AddVert(Vert(b + ext + n * wb, c));
            vh.AddVert(Vert(b + ext - n * wb, c));
            vh.AddVert(Vert(a - ext - n * wa, c));
            vh.AddTriangle(s, s + 1, s + 2);
            vh.AddTriangle(s, s + 2, s + 3);
        }
    }

    public static void Rect(VertexHelper vh, Rect r, Color32 c)
    {
        int s = vh.currentVertCount;
        vh.AddVert(Vert(new Vector2(r.xMin, r.yMin), c));
        vh.AddVert(Vert(new Vector2(r.xMin, r.yMax), c));
        vh.AddVert(Vert(new Vector2(r.xMax, r.yMax), c));
        vh.AddVert(Vert(new Vector2(r.xMax, r.yMin), c));
        vh.AddTriangle(s, s + 1, s + 2);
        vh.AddTriangle(s, s + 2, s + 3);
    }

    public static List<Vector2> RoundRect(Rect r, float radius, int segments = 8)
    {
        float rx = Mathf.Clamp(radius, 0f, r.width * 0.5f);
        float ry = Mathf.Clamp(radius, 0f, r.height * 0.5f);
        var pts = new List<Vector2>();
        Vector2[] centres =
        {
            new Vector2(r.xMax - rx, r.yMax - ry),
            new Vector2(r.xMin + rx, r.yMax - ry),
            new Vector2(r.xMin + rx, r.yMin + ry),
            new Vector2(r.xMax - rx, r.yMin + ry),
        };
        for (int corner = 0; corner < 4; corner++)
        {
            for (int i = 0; i <= segments; i++)
            {
                float a = (corner * 90f + 90f * i / segments) * Mathf.Deg2Rad;
                pts.Add(centres[corner] + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry));
            }
        }
        return pts;
    }

    /// <summary>A wobbly circle, for hand-drawn looking rings.</summary>
    public static List<Vector2> Circle(Vector2 centre, float radius, int segments = 40, float wobble = 0f, float phase = 0f)
    {
        var pts = new List<Vector2>(segments);
        for (int i = 0; i < segments; i++)
        {
            float a = Mathf.PI * 2f * i / segments;
            float r = radius * (1f + wobble * Mathf.Sin(a * 3f + phase) + wobble * 0.5f * Mathf.Sin(a * 5f + phase * 1.7f));
            pts.Add(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }
        return pts;
    }
}
