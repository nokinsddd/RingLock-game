using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class LeaderboardService : MonoBehaviour
{
    public static LeaderboardService Instance { get; private set; }

    [Header("Leaderboard ID (only endless score)")]
    [Tooltip("Техническое название таблицы в консоли Яндекс Игр. Только [a-zA-Z0-9].")]
    [SerializeField] private string endlessScoreId = "endlessscore";

    [Header("Timing")]
    [Tooltip("Минимальный интервал между запросами к лидербордам, сек.")]
    [SerializeField] private float minSendInterval = 1f;

    // Очередь: id -> последнее значение.
    private readonly Dictionary<string, int> pending = new Dictionary<string, int>();

    private bool sending;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (transform.parent != null)
        {
            Debug.LogWarning(
                "LeaderboardService: объект был не корневым. " +
                "Перемещаю в корень для корректного DontDestroyOnLoad."
            );

            transform.SetParent(null);
        }

        DontDestroyOnLoad(gameObject);

        NormalizeId();

        if (minSendInterval <= 0f)
            minSendInterval = 1f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (pending.Count > 0 && !sending && PlatformReady)
        {
            StartCoroutine(SendLoop());
        }
    }

    private static bool PlatformReady =>
        PlatformBootstrap.IsPlatformReady &&
        PlatformBootstrap.Platform != null;

    private void NormalizeId()
    {
        endlessScoreId = SanitizeId(endlessScoreId, "endlessscore");
    }

    private string SanitizeId(string id, string fallback)
    {
        if (string.IsNullOrWhiteSpace(id))
            return fallback;

        var sb = new StringBuilder(id.Length);

        for (int i = 0; i < id.Length; i++)
        {
            char c = id[i];

            if ((c >= 'a' && c <= 'z') ||
                (c >= 'A' && c <= 'Z') ||
                (c >= '0' && c <= '9'))
            {
                sb.Append(c);
            }
        }

        string result = sb.ToString();

        if (string.IsNullOrEmpty(result))
            result = fallback;

        if (result != id)
        {
            Debug.LogWarning(
                "LeaderboardService: ID '" + id +
                "' содержит недопустимые символы. Использую '" + result +
                "'. Маска Яндекс: [a-zA-Z0-9]"
            );
        }

        return result;
    }

    private void Enqueue(string id, int value)
    {
        if (string.IsNullOrEmpty(id) || value <= 0)
            return;

        pending[id] = value;

        if (!sending && PlatformReady)
        {
            StartCoroutine(SendLoop());
        }
    }

    private IEnumerator SendLoop()
    {
        if (sending)
            yield break;

        sending = true;

        while (pending.Count > 0)
        {
            if (!PlatformReady)
                break;

            string id = null;
            int value = 0;

            foreach (var kvp in pending)
            {
                id = kvp.Key;
                value = kvp.Value;
                break;
            }

            if (string.IsNullOrEmpty(id))
                break;

            pending.Remove(id);

            PlatformBootstrap.Platform.SubmitLeaderboardScore(id, value);

            yield return new WaitForSecondsRealtime(minSendInterval);
        }

        sending = false;
    }

    public void SubmitEndlessScore(int score)
    {
        Enqueue(endlessScoreId, score);
    }

    public void ShowEndlessScore()
    {
        Debug.Log(
            "LeaderboardService: внутриигровой лидерборд отключён. " +
            "Рекорды отправляются в Яндекс Игры и видны на страничке игры."
        );
    }
}