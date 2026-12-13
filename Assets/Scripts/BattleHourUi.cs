using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class BattleHourUi
{
    public static readonly Color Ink = new Color32(9, 15, 27, 255);
    public static readonly Color Surface = new Color32(23, 36, 55, 255);
    public static readonly Color Accent = new Color32(253, 184, 64, 255);
    public static readonly Color Muted = new Color32(156, 177, 201, 255);

    public static Font BodyFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    public static RectTransform Rect(Transform parent, string name)
    {
        var item = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)item.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static void Stretch(RectTransform rect, float inset = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    public static Text Label(Transform parent, string value, int size, Color color)
    {
        Text label = Rect(parent, value).gameObject.AddComponent<Text>();
        label.font = BodyFont;
        label.fontSize = size;
        label.color = color;
        label.text = value;
        label.alignment = TextAnchor.MiddleLeft;
        label.supportRichText = false;
        label.raycastTarget = false;
        return label;
    }

    public static Button Action(Transform parent, string caption, bool primary, UnityAction onClick, out Text label)
    {
        RectTransform rect = Rect(parent, caption);
        Image fill = rect.gameObject.AddComponent<Image>();
        fill.color = primary ? Accent : Surface;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        button.onClick.AddListener(onClick);
        label = Label(rect, caption, 32, primary ? Ink : Color.white);
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 22;
        label.resizeTextMaxSize = 32;
        Stretch(label.rectTransform, 10);
        return button;
    }
}
