using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))] // если у тебя есть объекты с Legacy Text — см. примечание ниже
public class LocalizedText : MonoBehaviour
{
    [Tooltip("Ключ локализации, напр. menu_title. Пусто = компонент ничего не делает.")]
    [SerializeField] private string key;

    private TMP_Text tmp;
    private UnityEngine.UI.Text legacy; // опционально, для смешанных сцен

    private void Awake()
    {
        tmp = GetComponent<TMP_Text>();
        legacy = GetComponent<UnityEngine.UI.Text>();
    }

    private void OnEnable()
    {
        LocalizationService.OnLanguageChanged += HandleLanguageChanged;
        Apply(); // самодостаточность: не ждём события, применяем текущий язык сразу
    }

    private void OnDisable()
    {
        LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(string _) => Apply();

    public void SetKey(string newKey)
    {
        key = newKey;
        Apply();
    }

    private void Apply()
    {
        if (string.IsNullOrEmpty(key))
            return;

        string text = LocalizationService.Get(key);

        if (tmp != null)
            tmp.text = text;
        if (legacy != null)
            legacy.text = text;
    }
}