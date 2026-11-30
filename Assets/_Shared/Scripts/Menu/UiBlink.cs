using UnityEngine;
using UnityEngine.UI;

public class UiBlink : MonoBehaviour
{
    public enum Mode { Sine, Flicker, Step }

    [SerializeField] private Graphic target;
    [SerializeField] private Mode mode = Mode.Sine;
    [SerializeField] private float minAlpha = 0.3f;
    [SerializeField] private float maxAlpha = 1f;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float phase;

    private float flickerUntil;
    private float flickerValue = 1f;

    public void Configure(Graphic graphic, Mode blinkMode, float min, float max, float spd, float ph)
    {
        target = graphic;
        mode = blinkMode;
        minAlpha = min;
        maxAlpha = max;
        speed = spd;
        phase = ph;
    }

    private void Awake()
    {
        if (target == null)
            target = GetComponent<Graphic>();
    }

    private void Update()
    {
        if (target == null)
            return;
        float t = Time.unscaledTime * speed + phase;
        float k;
        if (mode == Mode.Sine)
        {
            k = Mathf.Sin(t) * 0.5f + 0.5f;
        }
        else if (mode == Mode.Step)
        {
            k = Mathf.Repeat(t, 1f) < 0.5f ? 1f : 0f;
        }
        else
        {
            if (Time.unscaledTime > flickerUntil)
            {
                bool dip = Random.value < 0.12f;
                flickerValue = dip ? Random.Range(0f, 0.5f) : Random.Range(0.85f, 1f);
                flickerUntil = Time.unscaledTime + (dip ? Random.Range(0.04f, 0.12f) : Random.Range(0.2f, 1.4f) / Mathf.Max(speed, 0.01f));
            }
            k = flickerValue;
        }
        Color c = target.color;
        c.a = Mathf.Lerp(minAlpha, maxAlpha, k);
        target.color = c;
    }
}
