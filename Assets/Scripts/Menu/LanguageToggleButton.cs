using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Переключатель языка на TWO состояния (Toggle), а не цикл по списку.
// isOn=false -> offLanguageCode, isOn=true -> onLanguageCode.
// Спрайт и подпись отражают ТЕКУЩИЙ язык. Звук — автономный локальный
// AudioSource, мгновенный, без JuiceManager и без задержек.
[RequireComponent(typeof(Toggle))]
[RequireComponent(typeof(AudioSource))]
public class LanguageToggle : MonoBehaviour
{
    [Serializable]
    public class LanguageSpriteEntry
    {
        [Tooltip("Код языка, напр. ru / en. Совпадать с SupportedLanguages.")]
        public string code;
        [Tooltip("Спрайт для этого языка (иконка/флаг/буква).")]
        public Sprite sprite;
    }

    [Header("Visual")]
    [Tooltip("Image, в который ставится спрайт языка.")]
    [SerializeField] private Image spriteImage;

    [Tooltip("Подпись-эндоним ('Русский'/'English'). НЕ вешай LocalizedText. Можно оставить пустым — тогда только спрайт.")]
    [SerializeField] private TMP_Text labelText;

    [SerializeField] private bool compactLabel = true;

    [Header("Language Mapping (бинарный Toggle)")]
    [Tooltip("Язык, когда Toggle ВЫКЛЮЧЕН (isOn=false).")]
    [SerializeField] private string offLanguageCode = "ru";

    [Tooltip("Язык, когда Toggle ВКЛЮЧЁН (isOn=true). Должен отличаться от off.")]
    [SerializeField] private string onLanguageCode = "en";

    [Tooltip("Карта язык->спрайт. Заполни записи для off и on кодов.")]
    [SerializeField] private List<LanguageSpriteEntry> sprites = new List<LanguageSpriteEntry>();

    [Header("Sound (автономный, без JuiceManager)")]
    [SerializeField] private AudioClip clickClip;

    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.7f;

    [Tooltip("Уважать настройку SFX из сейва. Сними галку, если звук всегда.")]
    [SerializeField] private bool respectSfxSetting = true;

    private Toggle toggle;
    private AudioSource source;
    private UnityEngine.UI.Text legacyLabel;

    private void Awake()
    {
        toggle = GetComponent<Toggle>();
        source = GetComponent<AudioSource>();

        if (labelText == null)
            labelText = GetComponentInChildren<TMP_Text>(true);
        legacyLabel = GetComponentInChildren<UnityEngine.UI.Text>(true);

        // Ловушка Unity: на уже сериализованном компоненте volume может быть 0.
        if (volume <= 0f)
            volume = 0.7f;

        source.playOnAwake = false;
        source.spatialBlend = 0f;

        // Синхронизируем состояние Toggle с текущим языком БЕЗ notify,
        // чтобы onValueChanged не дёрнулся при инициализации (нет ложного звука/сейва).
        bool shouldBeOn = LocalizationService.CurrentLanguage == onLanguageCode;
        toggle.SetIsOnWithoutNotify(shouldBeOn);

        RefreshVisual();

        // Подписываемся ПОСЛЕ инициализации: клик пользователя -> HandleToggled,
        // программная инициализация выше -> не триггерит (SetIsOnWithoutNotify).
        toggle.onValueChanged.AddListener(HandleToggled);
    }

    private void OnEnable()
    {
        // Язык меняется только этим Toggle, поэтому isOn уже валиден между
        // включениями панели. Обновляем лишь визуал по текущему языку.
        RefreshVisual();
    }

    private void OnDestroy()
    {
        if (toggle != null)
            toggle.onValueChanged.RemoveListener(HandleToggled);
    }

    private void HandleToggled(bool isOn)
    {
        string target = isOn ? onLanguageCode : offLanguageCode;

        // Уже этот язык (крайне маловероятно, но защита от двойного сейва/звука).
        if (LocalizationService.CurrentLanguage == target)
        {
            RefreshVisual();
            return;
        }

        LocalizationService.SetLanguage(target);
        PersistChoice(target);
        RefreshVisual();
        PlayClick();   // мгновенно, без ожидания
    }

    private void RefreshVisual()
    {
        string lang = LocalizationService.CurrentLanguage;

        Sprite s = FindSprite(lang);
        if (spriteImage != null && s != null)
            spriteImage.sprite = s;

        string native = LocalizationService.CurrentNativeName;
        string label = compactLabel
            ? native
            : LocalizationService.Get("language_label") + ": " + native;

        if (labelText != null)
            labelText.text = label;
        if (legacyLabel != null)
            legacyLabel.text = label;
    }

    private Sprite FindSprite(string lang)
    {
        if (sprites == null || string.IsNullOrEmpty(lang))
            return null;

        for (int i = 0; i < sprites.Count; i++)
        {
            LanguageSpriteEntry e = sprites[i];
            if (e != null && e.code == lang && e.sprite != null)
                return e.sprite;
        }
        return null;
    }

    private void PlayClick()
    {
        if (respectSfxSetting && !IsSfxEnabled())
            return;

        if (clickClip != null && source != null)
            source.PlayOneShot(clickClip, volume);
    }

    private void PersistChoice(string code)
    {
        if (!SaveService.IsLoaded || SaveService.Data == null)
            return;

        SaveService.Data.language = code;
        SaveService.Save();
    }

    private static bool IsSfxEnabled()
    {
        if (!SaveService.IsLoaded || SaveService.Data == null)
            return true;

        return SaveService.Data.sfxEnabled;
    }
}