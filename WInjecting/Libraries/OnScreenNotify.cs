using UnityEngine;

namespace WInjecting.Libraries;

public class OnScreenNotify : MonoBehaviour
{
    public static OnScreenNotify? Instance { get; private set; }

    private class Msg
    {
        public string Text = "";
        public float Born;
        public float Life;
        public float Slot;
    }

    private const int MaxMessages = 4;
    private const float RowHeight = 40f;

    private readonly List<Msg> messages = new();
    private GUIStyle? style;
    private GUIStyle? shadow;

    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void SendIT(string msg, float duration = 2f)
    {
        if (Instance == null) return;
        Instance.Add(msg, duration);
    }

    private void Add(string text, float life)
    {
        while (messages.Count >= MaxMessages) messages.RemoveAt(0);
        messages.Add(new Msg { Text = text, Born = Time.unscaledTime, Life = life, Slot = messages.Count - 1 });
    }

    private void Update()
    {
        if (messages.Count == 0) return;

        float now = Time.unscaledTime;
        for (int i = messages.Count - 1; i >= 0; i--)
            if (now - messages[i].Born >= messages[i].Life) messages.RemoveAt(i);

        float k = 1f - Mathf.Exp(-14f * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        for (int i = 0; i < messages.Count; i++)
            messages[i].Slot += (i - messages[i].Slot) * k;
    }

    private void OnGUI()
    {
        if (messages.Count == 0) return;

        if (style == null)
        {
            style = new GUIStyle
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 28,
                richText = true
            };
            style.normal.textColor = Color.white;

            shadow = new GUIStyle(style);
            shadow.normal.textColor = Color.black;
        }

        if (Event.current.type != EventType.Repaint) return;

        float now = Time.unscaledTime;
        float baseY = Screen.height - 60f - RowHeight;
        Color old = GUI.color;

        for (int i = 0; i < messages.Count; i++)
        {
            Msg m = messages[i];
            float age = now - m.Born;
            float fadeIn = Mathf.Clamp01(age / 0.18f);
            float fadeOut = Mathf.Clamp01((m.Life - age) / 0.3f);
            float alpha = Mathf.Min(fadeIn, fadeOut);
            float rise = 1f - (1f - fadeIn) * (1f - fadeIn);

            float y = Mathf.Round(baseY - (messages.Count - 1 - m.Slot) * RowHeight + (1f - rise) * 10f);
            Rect rect = new Rect(Screen.width / 4f, y, Screen.width / 2f, RowHeight);

            GUI.color = new Color(1f, 1f, 1f, alpha * 0.55f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), m.Text, shadow);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(rect, m.Text, style);
        }

        GUI.color = old;
    }
}
