using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject shopPanel;

    [Header("Databases")]
    [SerializeField] private ShopDatabase shopDatabase;

    [Header("Main Menu UI")]
    [SerializeField] private Text titleText;
    [SerializeField] private Text progressText;
    [SerializeField] private Text loadingText;

    [Header("Currency")]
    [SerializeField] private TMP_Text coinsText;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button endlessButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button settingsBackButton;
    [SerializeField] private Button shopBackButton;

    [Header("Settings UI")]
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private Toggle sfxToggle;

    [Header("Toast")]
    [SerializeField] private TMP_Text toastText;
    [SerializeField] private CanvasGroup toastCanvasGroup;

    private const int ShopUnlockAfterLevel = 5;
    private const int EndlessUnlockAfterLevel = 10;

    [Header("Toast Timing")]
    [SerializeField] private float toastFadeInDuration = 0.2f;
    [SerializeField] private float toastHoldDuration = 2f;
    [SerializeField] private float toastFadeOutDuration = 0.35f;

    private Coroutine toastRoutine;

    [Header("Level Select")]
    [SerializeField] private LevelSelectManager levelSelect;

    private SaveData save;
    private bool menuPrepared;
    private bool waitingForSaves;
    private Coroutine saveWaitTimeoutRoutine;
    private const float SaveWaitTimeoutSeconds = 10f;

    public void OnShowEndlessLeaderboardClicked() => LeaderboardService.Instance?.ShowEndlessScore();

    private void Start()
    {
        PrepareToastVisual();
        ShowLoading();

        if (PlatformBootstrap.Instance == null)
        {
            Debug.LogError("PlatformBootstrap not found in Menu scene.");
            LoadLocalAndShowMenu();
            return;
        }

        // Если сохранения уже загружены, например вернулись из Game.
        if (SaveService.IsLoaded)
        {
            FinishMenuPreparation(true);
            return;
        }

        // Если платформа уже готова.
        if (PlatformBootstrap.IsPlatformReady)
        {
            HandlePlatformInitialized(true);
            return;
        }

        PlatformBootstrap.Instance.OnInitialized += HandlePlatformInitialized;
    }

    private void OnEnable()
    {
        LocalizationService.OnLanguageChanged += HandleLanguageChangedForLegacy;
    }

    private void OnDisable()
    {
        LocalizationService.OnLanguageChanged -= HandleLanguageChangedForLegacy;
    }

    private void HandleLanguageChangedForLegacy(string _)
    {
        ApplyLocalization();
    }

    private void OnDestroy()
    {
        if (PlatformBootstrap.Instance != null)
        {
            PlatformBootstrap.Instance.OnInitialized -= HandlePlatformInitialized;
            PlatformBootstrap.Instance.OnSavesReady -= HandleSavesReady;
        }
        LocalizationService.OnLanguageChanged -= HandleLanguageChangedForLegacy;
    }

    private void HandlePlatformInitialized(bool success)
    {
        if (PlatformBootstrap.Instance != null)
            PlatformBootstrap.Instance.OnInitialized -= HandlePlatformInitialized;

        if (SaveService.IsLoaded)
        {
            FinishMenuPreparation(success);
            return;
        }

        if (SaveService.LoadFromPlatform())
        {
            FinishMenuPreparation(success);
            return;
        }

        if (PlatformBootstrap.Instance != null && PlatformBootstrap.IsSavesReady)
        {
            // The platform finished loading, but the save is unreadable.
            // Keep the game playable without overwriting the cloud data.
            ShowToast(LocalizationService.Get("save_load_error"));
            SaveService.CreateFallbackSave();
            FinishMenuPreparation(success);
            return;
        }

        if (!success && (PlatformBootstrap.Instance == null || !PlatformBootstrap.IsPlatformReady))
        {
            SaveService.CreateFallbackSave();
            FinishMenuPreparation(false);
            return;
        }

        if (!waitingForSaves && PlatformBootstrap.Instance != null)
        {
            waitingForSaves = true;
            PlatformBootstrap.Instance.OnSavesReady += HandleSavesReady;
        }

        BeginSaveWaitTimeout();
        ShowLoading();
    }

    private void HandleSavesReady()
    {
        StopSaveWaitTimeout();

        if (PlatformBootstrap.Instance != null)
            PlatformBootstrap.Instance.OnSavesReady -= HandleSavesReady;

        waitingForSaves = false;

        if (SaveService.LoadFromPlatform())
        {
            FinishMenuPreparation(true);
            return;
        }

        ShowToast(LocalizationService.Get("save_load_error"));
        SaveService.CreateFallbackSave();
        FinishMenuPreparation(true);
    }

    private void BeginSaveWaitTimeout()
    {
        if (saveWaitTimeoutRoutine == null)
            saveWaitTimeoutRoutine = StartCoroutine(SaveWaitTimeoutRoutine());
    }

    private void StopSaveWaitTimeout()
    {
        if (saveWaitTimeoutRoutine != null)
        {
            StopCoroutine(saveWaitTimeoutRoutine);
            saveWaitTimeoutRoutine = null;
        }
    }

    private IEnumerator SaveWaitTimeoutRoutine()
    {
        yield return new WaitForSecondsRealtime(SaveWaitTimeoutSeconds);

        saveWaitTimeoutRoutine = null;

        if (menuPrepared || SaveService.IsLoaded)
            yield break;

        Debug.LogWarning("MenuManager: save did not load in time. Starting with in-memory save; writing is blocked.");
        waitingForSaves = false;
        ShowToast(LocalizationService.Get("save_load_error"));
        SaveService.CreateFallbackSave();
        FinishMenuPreparation(true);
    }

    private void LoadLocalAndShowMenu()
    {
        if (!SaveService.LoadFromPlatform())
        {
            ShowToast(LocalizationService.Get("save_load_error"));
            SaveService.CreateFallbackSave();
        }

        FinishMenuPreparation(false);
    }

    private void FinishMenuPreparation(bool platformSuccess)
    {
        if (menuPrepared)
            return;

        StopSaveWaitTimeout();
        PrepareMenuAndShow();

        if (!platformSuccess)
        {
            ShowToast(LocalizationService.Get("platform_offline"));
            Debug.LogWarning("Platform initialization failed or timed out. Using local mode.");
            return;
        }

        PlatformBootstrap.Instance?.NotifyGameReady();
    }

    private void PrepareMenuAndShow()
    {
        if (menuPrepared)
            return;

        menuPrepared = true;
        PlatformBootstrap.GameplayStop();
        save = SaveService.Data;

        if (shopDatabase != null)
            ShopService.SetDatabase(shopDatabase);

        ApplyLanguageFromPlatform();
        BindSettings();
        ApplyAudioSettings();

        ShowMainMenu();

        BindJuiceActions();
    }

    private void ApplyAudioSettings()
    {
        AudioListener.volume = 1f;

        bool musicOn = save == null || save.musicEnabled;
        bool sfxOn = save == null || save.sfxEnabled;

        if (MusicManager.Instance == null)
        {
            Debug.LogWarning("MenuManager: MusicManager.Instance == null. Проверь, есть ли активный объект с MusicManager в сцене Menu.");
        }

        MusicManager.Instance?.SetMusicEnabled(musicOn);
        MusicManager.Instance?.SetTickEnabled(sfxOn);

        MusicManager.Instance?.PlayMenu();
    }

    private void ShowLoading()
    {
        if (levelSelect != null)
        {
            levelSelect.Hide();
        }

        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        if (loadingText != null)
        {
            // Language is resolved after the platform responds. Keep the loading
            // text neutral until ApplyLocalization() can use the correct locale.
            loadingText.text = "...";
        }

        if (coinsText != null)
        {
            coinsText.text = "--";
        }

        SetButtonsInteractable(false);
    }

    public void ShowMainMenu()
    {
        if (levelSelect != null)
        {
            levelSelect.Hide();
        }

        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        SetButtonsInteractable(true);

        UpdateCoinsText();
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (playButton != null)
            playButton.interactable = interactable;

        if (endlessButton != null)
            endlessButton.interactable = interactable;

        if (settingsButton != null)
            settingsButton.interactable = interactable;

        if (shopButton != null)
            shopButton.interactable = interactable;

        if (quitButton != null)
            quitButton.interactable = interactable;
    }

    // Вызывается один раз при входе в меню, после того как save загружен и панели найдены.
    private void BindJuiceActions()
    {
        Wire(playButton,     OnPlayClicked);
        Wire(settingsButton, OnSettingsClicked);
        Wire(endlessButton,  OnEndlessClicked);
        Wire(shopButton,     OnShopClicked);
        Wire(quitButton,     OnQuitClicked);
        Wire(settingsBackButton,     OnBackClicked);
        Wire(shopBackButton,     OnShopBackClicked);   
    }

    private static void Wire(Button b, Action action)
    {
        if (b == null)
            return;

        ButtonJuice juice = b.GetComponent<ButtonJuice>();
        if (juice != null)
            juice.SetAction(action);
        else
            Debug.LogWarning("MenuManager: на кнопке '" + b.name + "' нет ButtonJuice, Action не повешен.");
    }

    private void ApplyLanguageFromPlatform()
    {
        LocalizationService.ApplyResolvedLanguage(
            save != null ? save.language : null,
            () => PlatformBootstrap.Platform?.GetPlayerLanguage());

        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        if (titleText != null)
        {
            titleText.text = LocalizationService.Get("menu_title");
        }

        if (loadingText != null && loadingPanel != null && loadingPanel.activeSelf)
        {
            loadingText.text = LocalizationService.Get("loading");
        }

        UpdateProgressText();
        UpdateCoinsText();
    }

    private void UpdateProgressText()
    {
        if (progressText != null && save != null)
        {
            progressText.text = LocalizationService.Format("menu_progress", save.currentLevel);
        }
    }

    private void BindSettings()
    {
        if (save == null)
            return;

        BindToggle(musicToggle, OnMusicChanged, save.musicEnabled);
        BindToggle(sfxToggle, OnSfxChanged, save.sfxEnabled);
    }

    private void BindToggle(Toggle toggle, UnityEngine.Events.UnityAction<bool> handler, bool value)
    {
        if (toggle == null)
            return;

        toggle.isOn = value;

        toggle.onValueChanged.AddListener(handler);
    }

    private void PrepareToastVisual()
    {
        if (toastText == null)
            return;

        toastText.raycastTarget = false;

        if (toastCanvasGroup == null)
        {
            toastCanvasGroup = toastText.GetComponent<CanvasGroup>();
        }

        if (toastCanvasGroup == null)
        {
            toastCanvasGroup = toastText.gameObject.AddComponent<CanvasGroup>();
        }

        toastCanvasGroup.interactable = false;
        toastCanvasGroup.blocksRaycasts = false;
        toastCanvasGroup.alpha = 0f;

        if (!toastText.gameObject.activeSelf)
        {
            toastText.gameObject.SetActive(true);
        }
    }

    private void OnMusicChanged(bool value)
    {
        if (save == null)
            return;

        save.musicEnabled = value;
        SaveService.Save();

        AudioListener.volume = 1f;

        MusicManager.Instance?.SetMusicEnabled(value);
    }

    private void OnSfxChanged(bool value)
    {
        if (save == null)
            return;

        save.sfxEnabled = value;
        SaveService.Save();

        MusicManager.Instance?.SetTickEnabled(value);
    }

    public void OnPlayClicked()
    {
        if (!SaveService.IsLoaded)
        {
            ShowToast(LocalizationService.Get("game_loading"));
            return;
        }

        if (levelSelect != null)
        {
            if (mainMenuPanel != null)
            {
                mainMenuPanel.SetActive(false);
            }

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }

            levelSelect.Show();
            return;
        }

        SceneManager.LoadScene("Game");
    }

    public void OnSettingsClicked()
    {
        mainMenuPanel?.SetActive(false);
        settingsPanel?.SetActive(true);
    }

    public void OnBackClicked()
    {
        settingsPanel?.SetActive(false);
        mainMenuPanel?.SetActive(true);
    }
    public void OnShopBackClicked()
    {
        shopPanel?.SetActive(false);
        mainMenuPanel?.SetActive(true);

        UpdateCoinsText();
    }

    public void OnEndlessClicked()
    {
        if (!SaveService.IsLoaded)
        {
            ShowToast(LocalizationService.Get("game_loading"));
            return;
        }

        if (IsEndlessUnlocked())
        {
            SceneManager.LoadScene("Endless");
            return;
        }

        ShowToast(LocalizationService.Format("endless_locked", EndlessUnlockAfterLevel));
    }

    private bool IsEndlessUnlocked()
    {
        if (save != null)
            return save.currentLevel > EndlessUnlockAfterLevel;

        if (SaveService.IsLoaded && SaveService.Data != null)
            return SaveService.Data.currentLevel > EndlessUnlockAfterLevel;

        return false;
    }

    public void OnShopClicked()
    {
        if (!SaveService.IsLoaded)
        {
            ShowToast(LocalizationService.Get("loading"));
            return;
        }

        if (!IsShopUnlocked())
        {
            ShowToast(LocalizationService.Format("shop_locked", ShopUnlockAfterLevel));
            return;
        }

        if (shopPanel == null)
        {
            ShowToast(LocalizationService.Get("shop_soon"));
            return;
        }

        var mgr = shopPanel.GetComponent<ShopManager>();
        if (mgr != null)
            mgr.Open();
        else
            shopPanel.SetActive(true);
    }

    private bool IsShopUnlocked()
    {
        if (save != null)
        {
            return save.currentLevel > ShopUnlockAfterLevel;
        }

        if (SaveService.IsLoaded && SaveService.Data != null)
        {
            return SaveService.Data.currentLevel > ShopUnlockAfterLevel;
        }

        return false;
    }

    public void OnQuitClicked()
    {
        Application.Quit();

        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

    private void ShowToast(string message)
    {
        if (toastText == null)
        {
            Debug.Log(message);
            return;
        }

        PrepareToastVisual();

        toastText.text = message;

        if (toastRoutine != null)
        {
            StopCoroutine(toastRoutine);
        }

        toastRoutine = StartCoroutine(ToastRoutine());
    }

    private IEnumerator ToastRoutine()
    {
        if (toastCanvasGroup == null)
        {
            yield return new WaitForSecondsRealtime(toastHoldDuration);

            if (toastText != null)
            {
                toastText.text = string.Empty;
            }

            toastRoutine = null;
            yield break;
        }

        toastCanvasGroup.alpha = 0f;

        yield return FadeToast(0f, 1f, toastFadeInDuration);

        yield return new WaitForSecondsRealtime(toastHoldDuration);

        yield return FadeToast(1f, 0f, toastFadeOutDuration);

        if (toastText != null)
        {
            toastText.text = string.Empty;
        }

        toastCanvasGroup.alpha = 0f;
        toastRoutine = null;
    }

    private IEnumerator FadeToast(float from, float to, float duration)
    {
        if (toastCanvasGroup == null)
            yield break;

        if (duration <= 0f)
        {
            toastCanvasGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            toastCanvasGroup.alpha = Mathf.Lerp(from, to, t);

            yield return null;
        }

        toastCanvasGroup.alpha = to;
    }

    private void UpdateCoinsText()
    {
        if (coinsText == null)
            return;

        if (!SaveService.IsLoaded || SaveService.Data == null)
        {
            coinsText.text = "--";
            return;
        }

        int coins = Mathf.Max(0, SaveService.Data.coins);

        coinsText.text = LocalizationService.Format("coins_counter", coins.ToString("N0"));
    }
}