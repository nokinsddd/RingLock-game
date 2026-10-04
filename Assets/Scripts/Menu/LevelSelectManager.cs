using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LevelSelectManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Transform content;
    [SerializeField] private Button levelButtonPrefab;
    [SerializeField] private MenuManager menuManager;

    [Header("Optional UI")]
    [SerializeField] private TMP_Text titleTmpText;
    [SerializeField] private Text titleLegacyText;

    [Header("Colors")]
    [SerializeField] private Color unlockedColor = new Color(0.92f, 0.92f, 0.96f, 1f);

    [Tooltip("Цвет уже пройденного уровня.")]
    [SerializeField] private Color passedColor = new Color(0.25f, 1f, 0.55f, 1f);

    [Tooltip("Цвет пройденного уровня, который сейчас выбран.")]
    [SerializeField] private Color selectedPassedColor = new Color(0.65f, 1f, 0.78f, 1f);

    [Tooltip("Цвет невыбранного, но открытого непройденного уровня.")]
    [SerializeField] private Color selectedUnlockedColor = new Color(1f, 0.85f, 0.25f, 1f);

    private readonly List<GameObject> spawnedButtons = new List<GameObject>();

    public bool IsVisible => panel != null && panel.activeSelf;

    private void OnEnable()
    {
        if (IsVisible)
        {
            Rebuild();
        }
    }

    private void OnDisable()
    {
        ClearButtons();
    }

    public void Show()
    {
        if (panel == null)
        {
            Debug.LogError("LevelSelectManager: panel is not assigned.");
            return;
        }

        panel.SetActive(true);
        ApplyLocalization();
        Rebuild();
    }

    public void Hide()
    {
        ClearButtons();

        if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    public void OnBackClicked()
    {
        if (menuManager != null)
        {
            menuManager.ShowMainMenu();
        }
        else
        {
            Hide();
        }
    }

    private void Rebuild()
{
    ClearButtons();

    if (content == null)
    {
        Debug.LogError("LevelSelectManager: content is not assigned.");
        return;
    }

    if (levelButtonPrefab == null)
    {
        Debug.LogError("LevelSelectManager: levelButtonPrefab is not assigned.");
        return;
    }

    if (!SaveService.IsLoaded)
    {
        Debug.LogWarning("LevelSelectManager: save is not loaded yet.");
        return;
    }

    SaveData save = SaveService.Data;

    if (save == null)
    {
        Debug.LogError("LevelSelectManager: SaveService.Data is null.");
        return;
    }

    int maxLevel = Mathf.Max(1, save.currentLevel);
    int selectedLevel = Mathf.Clamp(save.selectedLevel, 1, maxLevel);

    for (int level = 1; level <= maxLevel; level++)
    {
        GameObject buttonObject = Instantiate(levelButtonPrefab.gameObject, content);
        buttonObject.SetActive(true);

        Button button = buttonObject.GetComponent<Button>();

        if (button == null)
        {
            button = buttonObject.GetComponentInChildren<Button>();
        }

        if (button == null)
        {
            Debug.LogWarning($"LevelSelectManager: prefab '{levelButtonPrefab.name}' has no Button component.");
            Destroy(buttonObject);
            continue;
        }

        SetButtonText(buttonObject, level.ToString());

        bool isPassed = level < save.currentLevel;
        bool isSelected = level == selectedLevel;

        Color baseColor;

        if (isPassed && isSelected)
        {
            baseColor = selectedPassedColor;
        }
        else if (isPassed)
        {
            baseColor = passedColor;
        }
        else if (isSelected)
        {
            baseColor = selectedUnlockedColor;
        }
        else
        {
            baseColor = unlockedColor;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = baseColor;
        colors.highlightedColor = Color.Lerp(baseColor, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.22f);
        colors.selectedColor = baseColor;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 1f);

        button.colors = colors;

        int capturedLevel = level;
        button.onClick.AddListener(() => OnLevelClicked(capturedLevel));

        spawnedButtons.Add(buttonObject);
    }
}

    private void OnLevelClicked(int level)
    {
        if (!SaveService.IsLoaded)
        {
            Debug.LogWarning("LevelSelectManager: save is not loaded.");
            return;
        }

        SaveData save = SaveService.Data;

        if (save == null)
        {
            return;
        }

        if (level < 1 || level > save.currentLevel)
        {
            return;
        }

        save.selectedLevel = level;
        SaveService.Save();

        SceneManager.LoadScene("Game");
    }

    private void ClearButtons()
    {
        for (int i = 0; i < spawnedButtons.Count; i++)
        {
            if (spawnedButtons[i] != null)
            {
                Destroy(spawnedButtons[i]);
            }
        }

        spawnedButtons.Clear();
    }

    private void SetButtonText(GameObject root, string text)
    {
        TMP_Text tmpText = root.GetComponentInChildren<TMP_Text>(true);

        if (tmpText != null)
        {
            tmpText.text = text;
            return;
        }

        Text legacyText = root.GetComponentInChildren<Text>(true);

        if (legacyText != null)
        {
            legacyText.text = text;
        }
    }

    private void ApplyLocalization()
    {
        string title = LocalizationService.Get("level_select_title");

        if (titleTmpText != null)
        {
            titleTmpText.text = title;
        }

        if (titleLegacyText != null)
        {
            titleLegacyText.text = title;
        }
    }
}