using UnityEngine;

public class UiBob : MonoBehaviour
{
    [SerializeField] private Vector2 amplitude = new Vector2(0f, 6f);
    [SerializeField] private float speed = 2f;
    [SerializeField] private float phase;
    [SerializeField] private float squash;

    private RectTransform rect;
    private Vector2 basePosition;
    private Vector3 baseScale;

    public void Configure(Vector2 amp, float spd, float ph, float squashAmount)
    {
        amplitude = amp;
        speed = spd;
        phase = ph;
        squash = squashAmount;
    }

    private void Awake()
    {
        rect = (RectTransform)transform;
        basePosition = rect.anchoredPosition;
        baseScale = rect.localScale;
    }

    private void Update()
    {
        float t = Time.unscaledTime * speed + phase;
        float s = Mathf.Sin(t);
        rect.anchoredPosition = basePosition + new Vector2(Mathf.Sin(t * 0.5f) * amplitude.x, s * amplitude.y);
        if (squash != 0f)
            rect.localScale = new Vector3(baseScale.x * (1f - s * squash), baseScale.y * (1f + s * squash), baseScale.z);
    }
}
