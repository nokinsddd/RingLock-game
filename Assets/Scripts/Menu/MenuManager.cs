using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Main Menu UI")]
    [SerializeField] private Text titleText;
    [SerializeField] private Text progressText;
    [SerializeField] private Text loadingText;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button quitButton;

    [Header("Settings UI")]
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private Toggle sfxToggle;

    [Header("Toast")]
    [SerializeField] private Text toastText;

    [Header("Level Select")]
    [SerializeField] private LevelSelectManager levelSelect;

    private SaveData save;

    private void Start()
    {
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
            PrepareMenuAndShow();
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

    private void OnDestroy()
    {
        if (PlatformBootstrap.Instance != null)
        {
            PlatformBootstrap.Instance.OnInitialized -= HandlePlatformInitialized;
        }
    }

    private void HandlePlatformInitialized(bool success)
    {
        SaveService.LoadFromPlatform();

        PrepareMenuAndShow();

        if (!success)
        {
            ShowToast("Платформа недоступна. Игра работает в локальном режиме.");
            Debug.LogWarning("Platform initialization failed or timed out. Using local mode.");
            return;
        }

        PlatformBootstrap.Instance.NotifyGameReady();
    }

    private void LoadLocalAndShowMenu()
    {
        SaveService.LoadFromPlatform();
        PrepareMenuAndShow();
    }

    private void PrepareMenuAndShow()
    {
        save = SaveService.Data;

        ApplyLanguageFromPlatform();
        BindSettings();
        UpdateProgressText();

        ShowMainMenu();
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
            loadingText.text = "Загрузка...";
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
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (playButton != null)
            playButton.interactable = interactable;

        if (settingsButton != null)
            settingsButton.interactable = interactable;

        if (shopButton != null)
            shopButton.interactable = interactable;

        if (quitButton != null)
            quitButton.interactable = interactable;
    }

    private void ApplyLanguageFromPlatform()
    {
        string language = PlatformBootstrap.Platform?.GetPlayerLanguage();

        LocalizationService.SetLanguage(language);
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        if (titleText != null)
        {
            titleText.text = LocalizationService.Get("menu_title");
        }

        UpdateProgressText();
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

        if (musicToggle != null)
        {
            musicToggle.isOn = save.musicEnabled;
            musicToggle.onValueChanged.RemoveAllListeners();
            musicToggle.onValueChanged.AddListener(OnMusicChanged);
        }

        if (sfxToggle != null)
        {
            sfxToggle.isOn = save.sfxEnabled;
            sfxToggle.onValueChanged.RemoveAllListeners();
            sfxToggle.onValueChanged.AddListener(OnSfxChanged);
        }
    }

    private void OnMusicChanged(bool value)
    {
        if (save == null)
            return;

        save.musicEnabled = value;
        SaveService.Save();

        AudioListener.volume = value ? 1f : 0f;
    }

    private void OnSfxChanged(bool value)
    {
        if (save == null)
            return;

        save.sfxEnabled = value;
        SaveService.Save();
    }

    public void OnPlayClicked()
    {
        if (!SaveService.IsLoaded)
        {
            ShowToast("Игра ещё загружается.");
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

    public void OnShopClicked()
    {
        ShowToast(LocalizationService.Get("shop_locked"));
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

        toastText.text = message;
        toastText.gameObject.SetActive(true);

        CancelInvoke(nameof(HideToast));
        Invoke(nameof(HideToast), 2f);
    }

    private void HideToast()
    {
        if (toastText != null)
        {
            toastText.gameObject.SetActive(false);
        }
    }
}