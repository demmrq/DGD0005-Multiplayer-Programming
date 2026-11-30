using System.Collections.Generic;
using UnityEngine;

public class UiScroller : MonoBehaviour
{
    [SerializeField] private Vector2 velocity = new Vector2(60f, 0f);
    [SerializeField] private float swayAmount;
    [SerializeField] private float swaySpeed = 1f;
    [SerializeField] private bool randomizeOnWrap;

    private readonly List<RectTransform> items = new List<RectTransform>();
    private readonly List<float> seeds = new List<float>();
    private readonly List<Vector2> positions = new List<Vector2>();
    private RectTransform rect;

    public void Configure(Vector2 speed, float sway, float swayFrequency, bool randomize)
    {
        velocity = speed;
        swayAmount = sway;
        swaySpeed = swayFrequency;
        randomizeOnWrap = randomize;
    }

    private void Start()
    {
        rect = (RectTransform)transform;
        foreach (Transform child in transform)
        {
            RectTransform rt = child as RectTransform;
            if (rt == null)
                continue;
            items.Add(rt);
            seeds.Add(Random.value * 100f);
            positions.Add(rt.anchoredPosition);
        }
    }

    private void Update()
    {
        if (rect == null)
            return;
        Vector2 half = rect.rect.size * 0.5f;
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < items.Count; i++)
        {
            Vector2 p = positions[i] + velocity * dt;
            Vector2 itemHalf = items[i].rect.size * 0.5f;
            if (velocity.x > 0f && p.x - itemHalf.x > half.x)
                p.x = -half.x - itemHalf.x;
            if (velocity.x < 0f && p.x + itemHalf.x < -half.x)
                p.x = half.x + itemHalf.x;
            if (velocity.y > 0f && p.y - itemHalf.y > half.y)
            {
                p.y = -half.y - itemHalf.y;
                if (randomizeOnWrap)
                    p.x = Random.Range(-half.x, half.x);
            }
            if (velocity.y < 0f && p.y + itemHalf.y < -half.y)
            {
                p.y = half.y + itemHalf.y;
                if (randomizeOnWrap)
                    p.x = Random.Range(-half.x, half.x);
            }
            positions[i] = p;
            float sway = swayAmount != 0f ? Mathf.Sin(Time.unscaledTime * swaySpeed + seeds[i]) * swayAmount : 0f;
            items[i].anchoredPosition = p + new Vector2(sway, 0f);
        }
    }
}
