using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System;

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
    
    [Header("Buttons")]
    [SerializeField] private Button backButton;

    [Header("Colors")]
    [SerializeField] private Color unlockedColor = new Color(0.92f, 0.92f, 0.96f, 1f);

    [Tooltip("Цвет уже пройденного уровня.")]
    [SerializeField] private Color passedColor = new Color(0.25f, 1f, 0.55f, 1f);

    [Tooltip("Цвет пройденного уровня, который сейчас выбран.")]
    [SerializeField] private Color selectedPassedColor = new Color(0.65f, 1f, 0.78f, 1f);

    [Tooltip("Цвет невыбранного, но открытого непройденного уровня.")]
    [SerializeField] private Color selectedUnlockedColor = new Color(1f, 0.85f, 0.25f, 1f);

    [Header("Level Data")]
    [Tooltip("Назначь тот же LevelDatabase.asset, что и в GameManager. " +
            "Нужен, чтобы не рисовать узлы, которых нет в базе.")]
    [SerializeField] private LevelDatabase levelDatabase;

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

        BindJuiceActions();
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

        int savedMax = Mathf.Max(1, save.currentLevel);

        int dbMax = (levelDatabase != null && levelDatabase.MaxLevelId > 0)
            ? levelDatabase.MaxLevelId
            : int.MaxValue;

        int maxLevel = Mathf.Min(savedMax, dbMax);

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

            int stars = SaveService.GetStars(level);
            bool isPassed = stars > 0;
            bool isSelected = level == selectedLevel;

            SetLevelLabel(buttonObject, level, stars);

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

            RectTransform rect = buttonObject.GetComponent<RectTransform>();

            if (rect != null)
            {
                rect.localScale = isSelected ? Vector3.one * 1.08f : Vector3.one;
            }

            int capturedLevel = level;

            ButtonJuice juice = buttonObject.GetComponent<ButtonJuice>();

            if (juice != null)
            {
                juice.SetAction(() => OnLevelClicked(capturedLevel));
            }
            else
            {
                button.onClick.AddListener(() => OnLevelClicked(capturedLevel));
            }

            spawnedButtons.Add(buttonObject);
        }
    }

    private void BindJuiceActions()
    {
        Wire(backButton, OnBackClicked);
    }

    private static void Wire(Button button, Action action)
    {
        if (button == null)
            return;

        ButtonJuice juice = button.GetComponent<ButtonJuice>();

        if (juice != null)
        {
            juice.SetAction(action);
        }
        else
        {
            Debug.LogWarning(
                "LevelSelectManager: на кнопке '" + button.name + "' нет ButtonJuice. " +
                "Action не был назначен."
            );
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

    private void SetLevelLabel(GameObject root, int level, int stars)
    {
        string levelText = level.ToString();
        string starsText = stars > 0 ? new string('*', stars) : string.Empty;

        bool hasStarsObject = SetChildText(root, "StarsText", starsText);

        if (!hasStarsObject && stars > 0)
        {
            levelText = level + "\n" + starsText;
        }

        SetChildText(root, "LevelText", levelText);

        // Fallback, если структура префаба другая.
        if (!HasNamedChild(root, "LevelText"))
        {
            SetAnyText(root, levelText);
        }
    }

    private bool SetChildText(GameObject root, string childName, string value)
    {
        Transform child = root.transform.Find(childName);

        if (child == null)
            return false;

        TMPro.TMP_Text tmpText = child.GetComponent<TMPro.TMP_Text>();

        if (tmpText != null)
        {
            tmpText.text = value;
            return true;
        }

        UnityEngine.UI.Text legacyText = child.GetComponent<UnityEngine.UI.Text>();

        if (legacyText != null)
        {
            legacyText.text = value;
            return true;
        }

        return false;
    }

    private bool HasNamedChild(GameObject root, string childName)
    {
        return root.transform.Find(childName) != null;
    }

    private void SetAnyText(GameObject root, string value)
    {
        TMPro.TMP_Text tmpText = root.GetComponentInChildren<TMPro.TMP_Text>(true);

        if (tmpText != null)
        {
            tmpText.text = value;
            return;
        }

        UnityEngine.UI.Text legacyText = root.GetComponentInChildren<UnityEngine.UI.Text>(true);

        if (legacyText != null)
        {
            legacyText.text = value;
        }
    }
}