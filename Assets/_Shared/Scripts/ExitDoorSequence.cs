using System.Collections.Generic;
using UnityEngine;

public class ExitDoorSequence : MonoBehaviour
{
    [SerializeField] private SpriteRenderer doorSprite;
    [SerializeField] private Rect panelPixels = new Rect(28f, 16f, 136f, 176f);
    [SerializeField] private Color interiorColor = new Color(0.04f, 0.05f, 0.08f, 1f);
    [SerializeField] private float openTime = 0.4f;
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float fadeTime = 0.35f;
    [SerializeField] private float maxWalkTime = 1f;
    [SerializeField] private float gatherRange = 3f;

    private readonly List<PlayerController> players = new List<PlayerController>();
    private readonly Dictionary<PlayerController, float> fadeStart = new Dictionary<PlayerController, float>();
    private Transform leftPanel;
    private Transform rightPanel;
    private bool built;
    private float timer;
    private float closeStart = -1f;

    private void OnEnable()
    {
        Build();
        timer = 0f;
        closeStart = -1f;
        SetPanels(1f);
        players.Clear();
        fadeStart.Clear();
        foreach (PlayerController p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            if (Mathf.Abs(p.transform.position.x - DoorX) > gatherRange)
                continue;
            players.Add(p);
            if (p.IsOwner)
                p.enabled = false;
        }
    }

    private float DoorX => doorSprite != null ? doorSprite.transform.position.x : transform.position.x;

    private void Build()
    {
        if (built || doorSprite == null || doorSprite.sprite == null)
            return;
        built = true;
        Sprite source = doorSprite.sprite;
        float ppu = source.pixelsPerUnit;
        Rect r = source.rect;
        Vector2 pivot = source.pivot;
        float half = panelPixels.width * 0.5f;
        float centerY = (panelPixels.y + panelPixels.height * 0.5f - pivot.y) / ppu;
        float leftX = (panelPixels.x - pivot.x) / ppu;
        float rightX = (panelPixels.x + panelPixels.width - pivot.x) / ppu;

        Texture2D white = new Texture2D(1, 1);
        white.SetPixel(0, 0, Color.white);
        white.Apply();
        Sprite pixel = Sprite.Create(white, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        SpriteRenderer interior = CreateChild("Interior", pixel, doorSprite.sortingOrder + 1);
        interior.color = interiorColor;
        interior.transform.localPosition = new Vector3((leftX + rightX) * 0.5f, centerY, 0f);
        interior.transform.localScale = new Vector3(panelPixels.width / ppu, panelPixels.height / ppu, 1f);

        Rect leftRect = new Rect(r.x + panelPixels.x, r.y + panelPixels.y, half, panelPixels.height);
        Rect rightRect = new Rect(r.x + panelPixels.x + half, r.y + panelPixels.y, half, panelPixels.height);
        leftPanel = CreateChild("LeftPanel", Sprite.Create(source.texture, leftRect, new Vector2(0f, 0.5f), ppu), doorSprite.sortingOrder + 2).transform;
        rightPanel = CreateChild("RightPanel", Sprite.Create(source.texture, rightRect, new Vector2(1f, 0.5f), ppu), doorSprite.sortingOrder + 2).transform;
        leftPanel.localPosition = new Vector3(leftX, centerY, 0f);
        rightPanel.localPosition = new Vector3(rightX, centerY, 0f);
    }

    private SpriteRenderer CreateChild(string childName, Sprite sprite, int order)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.sharedMaterial = doorSprite.sharedMaterial;
        return sr;
    }

    private void SetPanels(float closedAmount)
    {
        if (leftPanel == null || rightPanel == null)
            return;
        float s = Mathf.Clamp01(closedAmount);
        leftPanel.localScale = new Vector3(s, 1f, 1f);
        rightPanel.localScale = new Vector3(s, 1f, 1f);
    }

    private void FixedUpdate()
    {
        foreach (PlayerController p in players)
        {
            if (p == null || !p.IsOwner)
                continue;
            Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
            if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic)
                continue;
            float dx = DoorX - rb.position.x;
            float vx = Mathf.Abs(dx) < 0.05f ? 0f : Mathf.Clamp(dx * 8f, -walkSpeed, walkSpeed);
            rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (closeStart < 0f)
            SetPanels(1f - Smooth(timer / openTime));
        else
            SetPanels(Smooth((timer - closeStart) / openTime));

        if (timer < openTime)
            return;

        bool allFaded = true;
        foreach (PlayerController p in players)
        {
            if (p == null)
                continue;
            float start;
            if (!fadeStart.TryGetValue(p, out start))
            {
                bool arrived = Mathf.Abs(p.transform.position.x - DoorX) < 0.2f;
                if (!arrived && timer < openTime + maxWalkTime)
                {
                    allFaded = false;
                    continue;
                }
                start = timer;
                fadeStart[p] = start;
            }
            float alpha = 1f - Mathf.Clamp01((timer - start) / fadeTime);
            SetAlpha(p, alpha);
            if (alpha > 0f)
                allFaded = false;
        }

        if (allFaded && closeStart < 0f)
            closeStart = timer;
    }

    private static void SetAlpha(PlayerController p, float alpha)
    {
        foreach (SpriteRenderer sr in p.GetComponentsInChildren<SpriteRenderer>())
        {
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }
}
