using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PixelInputBox : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private PixelText display;
    [SerializeField] private string placeholder = "CODE";
    [SerializeField] private string allowed = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    [SerializeField] private int maxLength = 8;
    [SerializeField] private Color frameIdle = new Color(0.42f, 0.5f, 0.62f);
    [SerializeField] private Color frameFocused = new Color(0.22f, 0.84f, 0.91f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color placeholderColor = new Color(0.35f, 0.4f, 0.47f);

    public UnityEvent onSubmit = new UnityEvent();

    private static PixelInputBox focused;
    private Image frame;
    private string value = "";
    private bool subscribed;

    public string Value
    {
        get { return value; }
        set { this.value = Filter(value); }
    }

    public bool IsFocused => focused == this;

    public void Configure(PixelText text, string placeholderText, string allowedChars, int length)
    {
        display = text;
        placeholder = placeholderText;
        allowed = allowedChars;
        maxLength = length;
    }

    private void Awake()
    {
        frame = GetComponent<Image>();
    }

    private void OnDisable()
    {
        if (IsFocused)
            Unfocus();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Focus();
    }

    public void Focus()
    {
        if (focused != null && focused != this)
            focused.Unfocus();
        focused = this;
        Keyboard kb = Keyboard.current;
        if (kb != null && !subscribed)
        {
            kb.onTextInput += OnText;
            subscribed = true;
        }
    }

    public void Unfocus()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && subscribed)
            kb.onTextInput -= OnText;
        subscribed = false;
        if (focused == this)
            focused = null;
    }

    private void OnText(char c)
    {
        if (!IsFocused || char.IsControl(c))
            return;
        value = Filter(value + c);
    }

    private string Filter(string input)
    {
        if (string.IsNullOrEmpty(input))
            return "";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char raw in input)
        {
            char c = char.ToUpperInvariant(raw);
            if (allowed.IndexOf(c) >= 0 && sb.Length < maxLength)
                sb.Append(c);
        }
        return sb.ToString();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (IsFocused && kb != null)
        {
            if (kb.backspaceKey.wasPressedThisFrame && value.Length > 0)
                value = value.Substring(0, value.Length - 1);
            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            if (ctrl && kb.vKey.wasPressedThisFrame)
                value = Filter(value + GUIUtility.systemCopyBuffer);
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                onSubmit.Invoke();
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, mouse.position.ReadValue(), null))
                Unfocus();
        }

        if (frame != null)
            frame.color = Color.Lerp(frame.color, IsFocused ? frameFocused : frameIdle, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
        if (display != null)
        {
            bool caret = IsFocused && Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            if (value.Length == 0 && !IsFocused)
            {
                display.Text = placeholder;
                display.Color = placeholderColor;
            }
            else
            {
                display.Text = value + (IsFocused && value.Length < maxLength ? (caret ? "_" : " ") : "");
                display.Color = textColor;
            }
        }
    }
}
