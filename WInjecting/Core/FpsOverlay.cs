using Photon.Pun;
using UnityEngine;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal sealed class FpsOverlay
{
    public static readonly string[] DisplayNames = { "Headset", "Window", "Both" };
    public static readonly string[] CornerNames = { "Top left", "Top right", "Bottom left", "Bottom right" };

    private const int Bars = 24;
    private const float BarStep = 0.15f;
    private const float TextStep = 0.25f;
    private const float Tau = 0.4f;
    private const float Margin = 14f;

    private static readonly Color Good = new Color(0.30f, 0.85f, 0.55f, 1f);
    private static readonly Color Warn = new Color(1.00f, 0.72f, 0.25f, 1f);
    private static readonly Color Bad = new Color(1.00f, 0.35f, 0.35f, 1f);

    private readonly float[] graph = new float[Bars];
    private int graphHead;
    private float intervalMax;
    private float nextBar, nextText, nextPing;
    private float smoothMs = 16.7f;
    private float health;
    private float shown;
    private bool primed;
    private int ping = -1;
    private string fpsText = "--";
    private string msText = "";
    private string pingText = "";

    private GUIStyle? numStyle, unitStyle, smallStyle;
    private float styleScale = -1f;
    private float numW, unitW, msW, pingW;
    private Texture2D? circle;

    public float Shown => shown;
    public Color Accent => HealthColor(health);
    public string FpsText => fpsText;
    public string MsText => msText;

    public static float Smooth(float previous, float sample, float dt, float tau)
        => previous + (sample - previous) * (1f - Mathf.Exp(-Mathf.Max(0f, dt) / Mathf.Max(0.0001f, tau)));

    public static float Health(float fps, float target)
    {
        float t = Mathf.Max(1f, target);
        return Mathf.Clamp01((t * 0.95f - fps) / (t * 0.45f));
    }

    public static Color HealthColor(float h) =>
        h < 0.5f ? Color.Lerp(Good, Warn, h * 2f) : Color.Lerp(Warn, Bad, (h - 0.5f) * 2f);

    private static float Ease(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    public void Tick(bool enabled)
    {
        float dt = Time.unscaledDeltaTime;
        shown = Mathf.MoveTowards(shown, enabled ? 1f : 0f, dt * 6f);
        if (shown <= 0f)
        {
            primed = false;
            return;
        }

        float ms = Mathf.Clamp(dt * 1000f, 0.1f, 250f);
        if (!primed)
        {
            primed = true;
            smoothMs = ms;
            health = Health(1000f / ms, Cfg.FpsTarget.Value);
            System.Array.Clear(graph, 0, Bars);
            intervalMax = 0f;
            nextBar = nextText = Time.unscaledTime;
        }

        smoothMs = Smooth(smoothMs, ms, dt, Tau);
        health = Smooth(health, Health(1000f / smoothMs, Cfg.FpsTarget.Value), dt, 0.3f);
        intervalMax = Mathf.Max(intervalMax, ms);

        float now = Time.unscaledTime;
        if (now >= nextBar)
        {
            nextBar = now + BarStep;
            graph[graphHead] = intervalMax;
            graphHead = (graphHead + 1) % Bars;
            intervalMax = 0f;
        }
        if (now >= nextText)
        {
            nextText = now + TextStep;
            fpsText = Mathf.RoundToInt(1000f / smoothMs).ToString();
            msText = smoothMs.ToString(smoothMs < 100f ? "F1" : "F0") + " ms";
        }
        if (Cfg.FpsShowPing.Value && now >= nextPing)
        {
            nextPing = now + 0.5f;
            ping = PhotonNetwork.IsConnected ? PhotonNetwork.GetPing() : -1;
            pingText = ping >= 0 ? ping + " ms" : "- ms";
        }
    }

    public void Draw()
    {
        if (shown <= 0.01f || Cfg.FpsDisplay.Value == 0 || Event.current.type != EventType.Repaint) return;

        float s = Cfg.FpsScale.Value;
        EnsureResources(s);
        if (numStyle == null || unitStyle == null || smallStyle == null || circle == null) return;

        bool showMs = Cfg.FpsShowMs.Value;
        bool showPing = Cfg.FpsShowPing.Value;
        bool showGraph = Cfg.FpsGraph.Value;

        float h = Mathf.Round(26f * s);
        float padX = Mathf.Round(h * 0.45f);
        float dot = Mathf.Round(7f * s);
        float gap = Mathf.Round(7f * s);
        float sep = Mathf.Round(10f * s);
        float barW = Mathf.Max(1f, Mathf.Round(2f * s));
        float barGap = Mathf.Max(1f, Mathf.Round(1f * s));
        float graphW = Bars * (barW + barGap) - barGap;

        float w = padX + dot + gap + numW + 3f * s + unitW;
        if (showMs) w += sep + msW;
        if (showPing) w += sep + pingW;
        if (showGraph) w += sep + graphW;
        w += padX;

        int corner = Cfg.FpsCorner.Value;
        bool right = corner == 1 || corner == 3;
        bool bottom = corner >= 2;
        float e = Ease(shown);
        float slide = (1f - e) * 8f * (bottom ? 1f : -1f);
        float x = right ? Screen.width - Margin - w : Margin;
        float y = (bottom ? Screen.height - Margin - h : Margin) + slide;
        float alpha = e * Cfg.FpsOpacity.Value;

        Color accent = HealthColor(health);
        Color old = GUI.color;

        PillAt(new Rect(x - 1f, y - 1f, w + 2f, h + 2f), new Color(1f, 1f, 1f, 0.07f * alpha));
        PillAt(new Rect(x, y, w, h), new Color(0.06f, 0.06f, 0.08f, 0.82f * alpha));

        float cx = x + padX;
        float cy = y + h * 0.5f;
        float glow = dot * 2.2f;
        Tex(new Rect(cx + dot * 0.5f - glow * 0.5f, cy - glow * 0.5f, glow, glow), new Color(accent.r, accent.g, accent.b, 0.20f * alpha), circle);
        Tex(new Rect(cx, cy - dot * 0.5f, dot, dot), new Color(accent.r, accent.g, accent.b, alpha), circle);
        cx += dot + gap;

        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(new Rect(cx, y, numW, h), fpsText, numStyle);
        cx += numW + 3f * s;
        GUI.Label(new Rect(cx, y, unitW, h), "fps", unitStyle);
        cx += unitW;

        if (showMs)
        {
            cx = Divider(cx, y, h, sep, alpha);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(cx, y, msW, h), msText, smallStyle);
            cx += msW;
        }
        if (showPing)
        {
            cx = Divider(cx, y, h, sep, alpha);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(cx, y, pingW, h), pingText, smallStyle);
            cx += pingW;
        }
        if (showGraph)
        {
            cx = Divider(cx, y, h, sep, alpha);
            DrawGraph(cx, y, h, barW, barGap, alpha);
        }

        GUI.color = old;
    }

    public void Dispose()
    {
        if (circle != null) UnityEngine.Object.Destroy(circle);
        circle = null;
        numStyle = unitStyle = smallStyle = null;
        styleScale = -1f;
    }

    private float Divider(float cx, float y, float h, float sep, float alpha)
    {
        Tex(new Rect(Mathf.Round(cx + sep * 0.5f), y + h * 0.28f, 1f, h * 0.44f), new Color(1f, 1f, 1f, 0.14f * alpha), null);
        return cx + sep;
    }

    private void DrawGraph(float x, float y, float h, float barW, float barGap, float alpha)
    {
        float areaH = h * 0.56f;
        float baseY = y + h * 0.5f + areaH * 0.5f;
        float targetMs = 1000f / Mathf.Max(1, Cfg.FpsTarget.Value);
        float top = targetMs * 2.5f;

        for (int i = 0; i < Bars; i++)
        {
            float v = graph[(graphHead + i) % Bars];
            float frac = v <= 0f ? 0.08f : Mathf.Clamp(v / top, 0.12f, 1f);
            Color c = v <= 0f
                ? new Color(1f, 1f, 1f, 0.10f)
                : HealthColor(Health(1000f / v, Cfg.FpsTarget.Value));
            float bh = Mathf.Max(1f, Mathf.Round(areaH * frac));
            Tex(new Rect(x + i * (barW + barGap), baseY - bh, barW, bh), new Color(c.r, c.g, c.b, (v <= 0f ? 1f : 0.85f) * alpha), null);
        }
    }

    private void PillAt(Rect r, Color c)
    {
        float cap = r.height * 0.5f;
        Tex(new Rect(r.x, r.y, cap, r.height), c, circle, new Rect(0f, 0f, 0.5f, 1f));
        Tex(new Rect(r.xMax - cap, r.y, cap, r.height), c, circle, new Rect(0.5f, 0f, 0.5f, 1f));
        Tex(new Rect(r.x + cap, r.y, r.width - r.height, r.height), c, null);
    }

    private static void Tex(Rect r, Color c, Texture? t, Rect? uv = null)
    {
        GUI.color = c;
        if (uv.HasValue) GUI.DrawTextureWithTexCoords(r, t != null ? t : Texture2D.whiteTexture, uv.Value);
        else GUI.DrawTexture(r, t != null ? t : Texture2D.whiteTexture);
    }

    private void EnsureResources(float scale)
    {
        if (circle == null) circle = MakeCircle();
        if (numStyle != null && Mathf.Approximately(scale, styleScale)) return;

        styleScale = scale;
        numStyle = new GUIStyle
        {
            fontSize = Mathf.RoundToInt(14f * scale),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight,
            clipping = TextClipping.Overflow
        };
        numStyle.normal.textColor = Color.white;

        unitStyle = new GUIStyle(numStyle)
        {
            fontSize = Mathf.RoundToInt(10f * scale),
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleLeft
        };
        unitStyle.normal.textColor = new Color(0.66f, 0.68f, 0.74f, 1f);

        smallStyle = new GUIStyle(unitStyle)
        {
            fontSize = Mathf.RoundToInt(11f * scale),
            alignment = TextAnchor.MiddleRight
        };
        smallStyle.normal.textColor = new Color(0.82f, 0.84f, 0.9f, 1f);

        numW = Mathf.Ceil(numStyle.CalcSize(new GUIContent("888")).x);
        unitW = Mathf.Ceil(unitStyle.CalcSize(new GUIContent("fps")).x);
        msW = Mathf.Ceil(smallStyle.CalcSize(new GUIContent("88.8 ms")).x);
        pingW = Mathf.Ceil(smallStyle.CalcSize(new GUIContent("888 ms")).x);
    }

    internal static Texture2D MakeCircle()
    {
        const int size = 64;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(c + 0.5f - d)));
            }
        }
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return t;
    }
}
