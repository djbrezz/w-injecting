using UnityEngine;

namespace WInjecting.Core;

internal class ColorSpec
{
    public static readonly string[] Names = { "Theme", "Custom", "Rainbow" };
    public static readonly string[] NamesWithDistance = { "Theme", "Custom", "Rainbow", "Distance" };

    public int Mode;
    public float Hue = 0.55f;
    public float Sat = 0.75f;
    public float RainbowSpeed = 0.2f;

    public Color Get(Color theme, float distance01 = 0f)
    {
        switch (Mode)
        {
            case 1:
                return Color.HSVToRGB(Hue, Sat, 1f);
            case 2:
                return Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * RainbowSpeed, 1f), 1f, 1f);
            case 3:
                return Color.Lerp(new Color(0.2f, 1f, 0.4f, 1f), new Color(1f, 0.25f, 0.25f, 1f), Mathf.Clamp01(distance01));
            default:
                return new Color(theme.r, theme.g, theme.b, 1f);
        }
    }
}
