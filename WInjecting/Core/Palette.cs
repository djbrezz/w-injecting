using UnityEngine;

namespace WInjecting.Core;

internal sealed class Pal
{
    public Color Window, Card, Button, Hover, Track, Accent, Alt;

    public Pal Copy() => new Pal
    {
        Window = Window, Card = Card, Button = Button, Hover = Hover, Track = Track, Accent = Accent, Alt = Alt
    };

    public static Pal Lerp(Pal a, Pal b, float t) => new Pal
    {
        Window = Color.Lerp(a.Window, b.Window, t),
        Card = Color.Lerp(a.Card, b.Card, t),
        Button = Color.Lerp(a.Button, b.Button, t),
        Hover = Color.Lerp(a.Hover, b.Hover, t),
        Track = Color.Lerp(a.Track, b.Track, t),
        Accent = Color.Lerp(a.Accent, b.Accent, t),
        Alt = Color.Lerp(a.Alt, b.Alt, t)
    };
}
