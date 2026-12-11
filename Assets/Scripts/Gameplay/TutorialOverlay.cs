using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal first-run tutorial overlay. It is created at runtime so it does not
/// require editing the Game scene or adding a prefab reference.
/// </summary>
public class TutorialOverlay : MonoBehaviour
{
    private Action onClosed;

    public static bool Show(string title, string body, string buttonText, Action onClosed)
    {
        try
        {
            GameObject root = new GameObject("TutorialOverlay");
            TutorialOverlay overlay = root.AddComponent<TutorialOverlay>();
            overlay.Build(title, body, buttonText, onClosed);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("TutorialOverlay: failed to create overlay: " + e.Message);
            return false;
        }
    }

    private void Build(string title, string body, string buttonText, Action onClosed)
    {
        this.onClosed = onClosed;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        GameObject panel = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image backdrop = panel.GetComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.72f);
        backdrop.raycastTarget = true;

        GameObject titleObject = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObject.transform.SetParent(panel.transform, false);
        ConfigureText(titleObject, title, 58f, FontStyles.Bold, new Vector2(0f, 260f), new Vector2(840f, 140f));
        titleObject.GetComponent<TextMeshProUGUI>().color = Color.white;

        GameObject bodyObject = new GameObject("Body", typeof(RectTransform), typeof(TextMeshProUGUI));
        bodyObject.transform.SetParent(panel.transform, false);
        ConfigureText(bodyObject, body, 38f, FontStyles.Normal, new Vector2(0f, 40f), new Vector2(800f, 300f));
        bodyObject.GetComponent<TextMeshProUGUI>().color = new Color(0.9f, 0.92f, 0.97f, 1f);

        GameObject buttonObject = new GameObject("Continue", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(panel.transform, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(420f, 112f);
        buttonRect.anchoredPosition = new Vector2(0f, -300f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.25f, 0.72f, 1f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(Close);

        GameObject buttonLabelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        buttonLabelObject.transform.SetParent(buttonObject.transform, false);
        ConfigureText(buttonLabelObject, buttonText, 38f, FontStyles.Bold, Vector2.zero, new Vector2(380f, 80f));
        buttonLabelObject.GetComponent<TextMeshProUGUI>().color = Color.white;
    }

    private static void ConfigureText(
        GameObject target,
        string text,
        float fontSize,
        FontStyles style,
        Vector2 position,
        Vector2 size)
    {
        RectTransform rect = target.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI label = target.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
    }

    private void Close()
    {
        Action callback = onClosed;
        onClosed = null;
        callback?.Invoke();
        Destroy(gameObject);
    }
}
