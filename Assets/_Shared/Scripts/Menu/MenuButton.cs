using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private PixelText label;
    [SerializeField] private PixelText arrow;
    [SerializeField] private Color frameNormal = new Color(0.42f, 0.5f, 0.62f);
    [SerializeField] private Color frameHover = new Color(0.22f, 0.84f, 0.91f);
    [SerializeField] private Color frameSelected = new Color(0.96f, 0.64f, 0.23f);
    [SerializeField] private Color frameDisabled = new Color(0.23f, 0.27f, 0.34f);
    [SerializeField] private Color labelNormal = new Color(0.79f, 0.83f, 0.9f);
    [SerializeField] private Color labelHover = Color.white;
    [SerializeField] private Color labelDisabled = new Color(0.35f, 0.4f, 0.47f);
    [SerializeField] private bool interactable = true;
    [SerializeField] private float hoverScale = 1.04f;

    public UnityEvent onClick = new UnityEvent();

    private Image frame;
    private bool hovered;
    private bool selected;
    private float punch;
    private float scale = 1f;
    private Vector3 baseScale = Vector3.one;
    private Vector2 arrowBase;

    public PixelText Label => label;

    public bool Interactable
    {
        get { return interactable; }
        set
        {
            interactable = value;
            if (!interactable)
                hovered = false;
        }
    }

    public bool Selected
    {
        get { return selected; }
        set { selected = value; }
    }

    public void Configure(PixelText buttonLabel, PixelText buttonArrow)
    {
        label = buttonLabel;
        arrow = buttonArrow;
    }

    private void Awake()
    {
        frame = GetComponent<Image>();
        baseScale = transform.localScale;
        if (arrow != null)
            arrowBase = arrow.GetRect().anchoredPosition;
    }

    private void OnEnable()
    {
        hovered = false;
        punch = 0f;
        scale = 1f;
        Apply(1f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (interactable)
            hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!interactable || eventData.button != PointerEventData.InputButton.Left)
            return;
        punch = 1f;
        onClick.Invoke();
    }

    private void Update()
    {
        Apply(Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
    }

    private void Apply(float t)
    {
        bool hot = hovered && interactable;
        float target = hot ? hoverScale : 1f;
        scale = Mathf.Lerp(scale, target, t);
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 5f);
        float s = scale - Mathf.Sin(punch * Mathf.PI) * 0.06f;
        transform.localScale = baseScale * s;

        Color f = !interactable ? frameDisabled : selected ? frameSelected : hot ? frameHover : frameNormal;
        Color l = !interactable ? labelDisabled : hot || selected ? labelHover : labelNormal;
        if (frame != null)
            frame.color = Color.Lerp(frame.color, f, t);
        if (label != null)
            label.Color = Color.Lerp(label.Color, l, t);
        if (arrow != null)
        {
            bool show = hot || selected;
            if (arrow.gameObject.activeSelf != show)
                arrow.gameObject.SetActive(show);
            if (show)
            {
                arrow.Color = selected && !hot ? frameSelected : frameHover;
                arrow.GetRect().anchoredPosition = arrowBase + new Vector2(Mathf.Sin(Time.unscaledTime * 8f) * 4f, 0f);
            }
        }
    }
}

public static class RectTransformExtensions
{
    public static RectTransform GetRect(this Component c)
    {
        return (RectTransform)c.transform;
    }
}
