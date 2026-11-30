using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class PixelText : MonoBehaviour
{
    public enum Align { Left, Center, Right }

    [SerializeField] private Texture2D atlas;
    [SerializeField] private string text = "";
    [SerializeField] private Color color = Color.white;
    [SerializeField] private int pixelSize = 4;
    [SerializeField] private Align alignment = Align.Center;
    [SerializeField] private bool shadow = true;
    [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.65f);

    private readonly List<Image> glyphs = new List<Image>();
    private readonly List<Image> shadows = new List<Image>();
    private RectTransform shadowRoot;
    private RectTransform glyphRoot;
    private bool dirty = true;

    public string Text
    {
        get { return text; }
        set
        {
            string v = value ?? "";
            if (text == v)
                return;
            text = v;
            dirty = true;
        }
    }

    public Color Color
    {
        get { return color; }
        set
        {
            if (color == value)
                return;
            color = value;
            ApplyColor();
        }
    }

    public int PixelSize
    {
        get { return pixelSize; }
        set
        {
            int v = Mathf.Max(1, value);
            if (pixelSize == v)
                return;
            pixelSize = v;
            dirty = true;
        }
    }

    public void Configure(Texture2D fontAtlas, string value, Color textColor, int size, Align align, bool useShadow)
    {
        atlas = fontAtlas;
        text = value ?? "";
        color = textColor;
        pixelSize = Mathf.Max(1, size);
        alignment = align;
        shadow = useShadow;
        dirty = true;
    }

    private void OnEnable()
    {
        dirty = true;
    }

    private void LateUpdate()
    {
        if (dirty)
            Rebuild();
    }

    private RectTransform EnsureRoot(ref RectTransform root, string rootName)
    {
        if (root != null)
            return root;
        Transform existing = transform.Find(rootName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(rootName, typeof(RectTransform));
        go.hideFlags = HideFlags.DontSave;
        root = go.GetComponent<RectTransform>();
        root.SetParent(transform, false);
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = Vector2.zero;
        return root;
    }

    private Image Take(List<Image> pool, RectTransform root, int index)
    {
        while (pool.Count <= index)
        {
            GameObject go = new GameObject("G", typeof(RectTransform), typeof(Image));
            go.hideFlags = HideFlags.DontSave;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            pool.Add(img);
        }
        Image result = pool[index];
        result.gameObject.SetActive(true);
        return result;
    }

    private void Rebuild()
    {
        dirty = false;
        EnsureRoot(ref shadowRoot, "ShadowGlyphs");
        EnsureRoot(ref glyphRoot, "Glyphs");
        shadowRoot.SetSiblingIndex(0);
        glyphRoot.SetSiblingIndex(1);

        int s = Mathf.Max(1, pixelSize);
        string[] lines = (text ?? "").Split('\n');
        float lineHeight = 10f * s;
        float totalHeight = lines.Length * lineHeight - 2f * s;
        float halfWidth = ((RectTransform)transform).rect.width * 0.5f;
        float top = totalHeight * 0.5f;
        int used = 0;

        for (int li = 0; li < lines.Length; li++)
        {
            string line = lines[li];
            float width = PixelFont.LineWidth(line, s);
            float x = alignment == Align.Left ? -halfWidth : alignment == Align.Right ? halfWidth - width : -width * 0.5f;
            float y = top - li * lineHeight - 8f * s + s;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c != ' ')
                {
                    Sprite sprite = PixelFont.Get(atlas, c);
                    Vector2 pos = new Vector2(Mathf.Round(x + i * PixelFont.CellWidth * s), Mathf.Round(y));
                    Vector2 size = new Vector2(PixelFont.CellWidth * s, PixelFont.CellHeight * s);
                    Image g = Take(glyphs, glyphRoot, used);
                    g.sprite = sprite;
                    g.rectTransform.sizeDelta = size;
                    g.rectTransform.anchoredPosition = pos;
                    if (shadow)
                    {
                        Image sh = Take(shadows, shadowRoot, used);
                        sh.sprite = sprite;
                        sh.rectTransform.sizeDelta = size;
                        sh.rectTransform.anchoredPosition = pos + new Vector2(s, -s);
                    }
                    used++;
                }
            }
        }

        for (int i = used; i < glyphs.Count; i++)
            glyphs[i].gameObject.SetActive(false);
        for (int i = shadow ? used : 0; i < shadows.Count; i++)
            shadows[i].gameObject.SetActive(false);
        ApplyColor();
    }

    private void ApplyColor()
    {
        foreach (Image g in glyphs)
            if (g != null)
                g.color = color;
        Color sc = new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowColor.a * color.a);
        foreach (Image g in shadows)
            if (g != null)
                g.color = sc;
    }
}
