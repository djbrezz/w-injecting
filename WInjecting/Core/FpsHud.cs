using UnityEngine;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal sealed class FpsHud
{
    private const float Distance = 0.9f;
    private const float CharSize = 0.0028f;
    private const float PillH = 0.03f;
    private const float EdgeX = 0.21f;
    private const float EdgeY = 0.125f;

    private GameObject? root;
    private GameObject? bg;
    private TextMesh? text;
    private MeshFilter? bgFilter;
    private Material? bgMat, textMat;
    private Texture2D? tex;
    private Mesh? mesh;
    private Font? font;
    private string lastText = "";
    private float lastWidth = -1f;

    public void Update(FpsOverlay o)
    {
        bool wanted = o.Shown > 0.01f && Cfg.FpsDisplay.Value != 1;
        Camera? cam = wanted ? Camera.main : null;
        if (cam == null)
        {
            if (root != null && root.activeSelf) root.SetActive(false);
            return;
        }

        if (root == null && !Build()) return;
        if (root == null || text == null || bgMat == null || textMat == null || font == null) return;

        if (!root.activeSelf) root.SetActive(true);
        if (root.transform.parent != cam.transform) root.transform.SetParent(cam.transform, false);

        Texture? atlas = font.material.mainTexture;
        if (textMat.mainTexture != atlas) textMat.mainTexture = atlas;

        float s = Cfg.FpsScale.Value;
        bool showMs = Cfg.FpsShowMs.Value;
        string plain = o.FpsText + " fps" + (showMs ? "   " + o.MsText : "");
        string hex = ColorUtility.ToHtmlStringRGB(o.Accent);
        string rich = "<color=#" + hex + ">" + o.FpsText + "</color> <color=#A8ADBD>fps</color>" +
                      (showMs ? "   <color=#D1D6E6>" + o.MsText + "</color>" : "");

        if (rich != lastText)
        {
            lastText = rich;
            text.text = rich;
        }

        float w = TextWidth(plain) + PillH * 1.0f;
        if (Mathf.Abs(w - lastWidth) > 0.0004f)
        {
            lastWidth = w;
            RebuildPill(w);
        }

        float t = o.Shown * o.Shown * (3f - 2f * o.Shown);
        float alpha = t * Cfg.FpsOpacity.Value;
        bgMat.color = new Color(0.06f, 0.06f, 0.08f, 0.82f * alpha);
        text.color = new Color(1f, 1f, 1f, alpha);

        int corner = Cfg.FpsCorner.Value;
        bool right = corner == 1 || corner == 3;
        bool bottom = corner >= 2;
        float x = right ? EdgeX - w * s * 0.5f : -EdgeX + w * s * 0.5f;
        float y = (bottom ? -EdgeY : EdgeY) + (1f - t) * 0.01f * (bottom ? -1f : 1f);
        root.transform.localPosition = new Vector3(x, y, Distance);
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one * s;
    }

    public void Dispose()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        if (mesh != null) UnityEngine.Object.Destroy(mesh);
        if (tex != null) UnityEngine.Object.Destroy(tex);
        if (textMat != null) UnityEngine.Object.Destroy(textMat);
        if (bgMat != null) UnityEngine.Object.Destroy(bgMat);
        root = null;
        mesh = null;
    }

    private bool Build()
    {
        font = LoadFont();
        if (font == null) return false;

        root = new GameObject("WInjecting_FpsHud");
        UnityEngine.Object.DontDestroyOnLoad(root);

        tex = FpsOverlay.MakeCircle();
        bgMat = Gfx.Material(Color.white);
        bgMat.mainTexture = tex;
        bgMat.renderQueue = 4000;

        bg = new GameObject("bg");
        bg.transform.SetParent(root.transform, false);
        bgFilter = bg.AddComponent<MeshFilter>();
        MeshRenderer bgr = bg.AddComponent<MeshRenderer>();
        bgr.sharedMaterial = bgMat;
        bgr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        bgr.receiveShadows = false;
        bgr.sortingOrder = 5;

        GameObject tgo = new GameObject("text");
        tgo.transform.SetParent(root.transform, false);
        tgo.transform.localPosition = new Vector3(0f, 0f, -0.001f);
        text = tgo.AddComponent<TextMesh>();
        text.font = font;
        text.fontSize = 64;
        text.fontStyle = FontStyle.Bold;
        text.characterSize = CharSize;
        text.richText = true;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        textMat = new Material(font.material) { renderQueue = 4001 };
        MeshRenderer tr = tgo.GetComponent<MeshRenderer>();
        tr.sharedMaterial = textMat;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        tr.sortingOrder = 6;

        root.SetActive(false);
        return true;
    }

    private float TextWidth(string s)
    {
        if (font == null || s.Length == 0) return 0f;
        font.RequestCharactersInTexture(s, 64, FontStyle.Bold);
        float px = 0f;
        foreach (char ch in s)
            if (font.GetCharacterInfo(ch, out CharacterInfo ci, 64, FontStyle.Bold)) px += ci.advance;
        return px * CharSize * 0.1f;
    }

    private void RebuildPill(float w)
    {
        if (bgFilter == null) return;
        float h = PillH;
        float cap = h * 0.5f;
        float x0 = -w * 0.5f, x1 = x0 + cap, x3 = w * 0.5f, x2 = x3 - cap;

        Vector3[] v =
        {
            new Vector3(x0, -cap, 0), new Vector3(x0, cap, 0), new Vector3(x1, cap, 0), new Vector3(x1, -cap, 0),
            new Vector3(x1, -cap, 0), new Vector3(x1, cap, 0), new Vector3(x2, cap, 0), new Vector3(x2, -cap, 0),
            new Vector3(x2, -cap, 0), new Vector3(x2, cap, 0), new Vector3(x3, cap, 0), new Vector3(x3, -cap, 0),
        };
        Vector2[] uv =
        {
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
        };
        int[] tris = { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 9, 10, 8, 10, 11 };

        if (mesh == null) mesh = new Mesh { name = "WInjecting_FpsPill" };
        mesh.Clear();
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        bgFilter.sharedMesh = mesh;
    }

    private static Font? LoadFont()
    {
        Font? f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f == null)
            try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 64);
        return f;
    }
}
