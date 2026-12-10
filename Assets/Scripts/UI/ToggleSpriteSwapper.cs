using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Toggle))]
public class ToggleSpriteSwapper : MonoBehaviour
{
    [Tooltip("Компонент Image, которому будем менять спрайт")]
    [SerializeField] private Image targetImage;

    [Header("Sprites")]
    [Tooltip("Спрайт, когда Toggle ВЫКЛЮЧЕН (Is On = false)")]
    [SerializeField] private Sprite offSprite;

    [Tooltip("Спрайт, когда Toggle ВКЛЮЧЕН (Is On = true)")]
    [SerializeField] private Sprite onSprite;

    private Toggle toggle;

    private void Awake()
    {
        toggle = GetComponent<Toggle>();

        if (targetImage == null)
        {
            targetImage = GetComponent<Image>();
        }

        toggle.onValueChanged.AddListener(UpdateSprite);

        UpdateSprite(toggle.isOn);
    }

    private void OnDestroy()
    {
        if (toggle != null)
        {
            toggle.onValueChanged.RemoveListener(UpdateSprite);
        }
    }

    private void UpdateSprite(bool isOn)
    {
        if (targetImage == null) return;

        if (isOn)
        {
            targetImage.sprite = onSprite;
        }
        else
        {
            targetImage.sprite = offSprite;
        }
    }
}