using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LeaderboardService : MonoBehaviour
{
    public static LeaderboardService Instance { get; private set; }

    [Header("Leaderboard IDs")]
    [Tooltip("Техническое название таблицы в Консоли Яндекс Игр. Должно совпадать символ в символ.")]
    [SerializeField] private string endlessScoreId = "endless_score";

    [Tooltip("Техническое название таблицы монет в Консоли Яндекс Игр.")]
    [SerializeField] private string coinsScoreId = "coins";

    [Header("Timing")]
    [Tooltip("Минимальный интервал между запросами к лидербордам, сек. Яндекс допускает не чаще 1 запроса в секунду.")]
    [SerializeField] private float minSendInterval = 1.1f;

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

        NormalizeIds();

        if (minSendInterval <= 0f)
            minSendInterval = 1.1f;

        SaveService.OnCoinsRecordBroken += HandleCoinsRecordBroken;
    }

    private void OnDestroy()
    {
        SaveService.OnCoinsRecordBroken -= HandleCoinsRecordBroken;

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

    private void NormalizeIds()
    {
        endlessScoreId = NormalizeId(endlessScoreId, "endless_score");
        coinsScoreId = NormalizeId(coinsScoreId, "coins");
    }

    private string NormalizeId(string id, string fallback)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogWarning("LeaderboardService: пустой ID лидерборда. Использую '" + fallback + "'.");
            return fallback;
        }

        string result = id.Trim();

        if (result != id)
        {
            Debug.LogWarning("LeaderboardService: ID лидерборда обрезан: '" + id + "' -> '" + result + "'.");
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

    private void HandleCoinsRecordBroken(int coins)
    {
        SubmitCoinsScore(coins);
    }

    public void SubmitEndlessScore(int score)
    {
        Enqueue(endlessScoreId, score);
    }

    public void SubmitCoinsScore(int coins)
    {
        Enqueue(coinsScoreId, coins);
    }

    public void ShowEndlessScore()
    {
        Debug.Log(
            "LeaderboardService: внутриигровой лидерборд отключён. " +
            "Рекорды отправляются в Яндекс Игры и видны на страничке игры."
        );
    }
}
