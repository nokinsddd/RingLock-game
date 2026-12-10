using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

public class JuiceManager : MonoBehaviour
{
    public static JuiceManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Canvas uiCanvas;
    [SerializeField] private RectTransform floatingTextRoot;

    [Header("Particle Prefabs")]
    [SerializeField] private GameObject successBurstPrefab;
    [SerializeField] private GameObject perfectBurstPrefab;
    [SerializeField] private GameObject badBurstPrefab;
    [SerializeField] private GameObject missBurstPrefab;
    [SerializeField] private GameObject winBurstPrefab;
    [SerializeField] private GameObject loseBurstPrefab;

    [Header("Floating Text")]
    [SerializeField] private GameObject floatingTextPrefab;
    [SerializeField] private float floatingTextLifetime = 0.85f;
    [SerializeField] private float floatingTextRise = 90f;
    [SerializeField] private Vector2 floatingTextSize = new Vector2(240f, 70f);

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip successClip;
    [SerializeField] private AudioClip perfectClip;
    [SerializeField] private AudioClip badClip;
    [SerializeField] private AudioClip missClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;
    [SerializeField] private AudioClip uiClickClip;

    [SerializeField, Range(0f, 1f)]
    private float sfxVolume = 0.8f;

    [Header("Camera Shake")]
    [SerializeField] private bool useCameraShake = true;
    [SerializeField] private float maxShakeMagnitude = 0.35f;

    [Header("Bonus Juice")]
    [SerializeField] private GameObject bonusBurstPrefab;
    [SerializeField] private AudioClip bonusClip;

    private Vector3 cameraOriginalPosition;
    private bool cameraPositionCached;

    private float shakeTimer;
    private float shakeDuration;
    private float shakeMagnitude;

    private GameObject originalSuccessBurst;
    private GameObject originalPerfectBurst;
    private GameObject originalBadBurst;
    private GameObject originalMissBurst;
    private bool effectCosmeticsCached;
    public AudioClip UiClickClip => uiClickClip;

    private readonly Dictionary<GameObject, Queue<GameObject>> pools =
        new Dictionary<GameObject, Queue<GameObject>>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        originalSuccessBurst = successBurstPrefab;
        originalPerfectBurst = perfectBurstPrefab;
        originalBadBurst = badBurstPrefab;
        originalMissBurst = missBurstPrefab;
        effectCosmeticsCached = true;
        ApplyEffectCosmetics();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (sfxSource == null)
            sfxSource = GetComponent<AudioSource>();

        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        CacheCameraPosition();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        UpdateCameraShake();
    }

    private void OnEnable()
    {
        ShopService.OnEquippedChanged += ApplyEffectCosmetics;
        ApplyEffectCosmetics();
    }

    private void OnDisable()
    {
        ShopService.OnEquippedChanged -= ApplyEffectCosmetics;
    }

    private void ApplyEffectCosmetics()
    {
        if (!effectCosmeticsCached)
            return;

        GameObject[] p = ShopService.GetCurrentHitEffectPrefabs();

        if (p != null && p.Length >= 4)
        {
            successBurstPrefab = p[0];
            perfectBurstPrefab = p[1];
            badBurstPrefab = p[2];
            missBurstPrefab = p[3];
        }
        else
        {
            successBurstPrefab = originalSuccessBurst;
            perfectBurstPrefab = originalPerfectBurst;
            badBurstPrefab = originalBadBurst;
            missBurstPrefab = originalMissBurst;
        }
    }

    // ============================================================
    // Success / Perfect
    // ============================================================

    public void PlaySuccess(Vector3 worldPos, bool perfect = false, int points = 0)
    {
        if (perfect)
        {
            SpawnParticle(perfectBurstPrefab, worldPos, Quaternion.identity, 1.2f);

            string message = points > 0
                ? LocalizationService.Format("hit_perfect_points", points)
                : LocalizationService.Get("hit_perfect");

            ShowFloatingText(
                message,
                worldPos,
                new Color(1f, 0.85f, 0.25f, 1f),
                1.15f
            );

            PlaySfx(perfectClip, 1f);
            Shake(0.18f, 0.16f);
        }
        else
        {
            SpawnParticle(successBurstPrefab, worldPos, Quaternion.identity, 1f);

            string message = points > 0
                ? LocalizationService.Format("hit_points", points)
                : LocalizationService.Get("hit_success");

            ShowFloatingText(
                message,
                worldPos,
                new Color(0.35f, 1f, 0.55f, 1f),
                1f
            );

            PlaySfx(successClip, 0.9f);
            Shake(0.08f, 0.1f);
        }
    }

    // ============================================================
    // Bad zone
    // ============================================================

    public void PlayBad(Vector3 worldPos, float timePenalty, bool progressLost = false)
    {
        SpawnParticle(badBurstPrefab, worldPos, Quaternion.identity, 1.1f);

        string message;

        if (timePenalty > 0.01f)
        {
            message = LocalizationService.Format(
                "hit_bad_time",
                FormatSeconds(timePenalty)
            );
        }
        else
        {
            message = LocalizationService.Get("hit_bad");
        }

        if (progressLost)
        {
            message += "\n" + LocalizationService.Get("progress_minus_one");
        }

        ShowFloatingText(
            message,
            worldPos,
            new Color(1f, 0.25f, 0.25f, 1f),
            1.1f
        );

        PlaySfx(badClip, 1f);
        Shake(0.25f, 0.2f);
    }

    // ============================================================
    // Miss
    // ============================================================

    public void PlayMiss(Vector3 worldPos, float timePenalty = 0f)
    {
        SpawnParticle(missBurstPrefab, worldPos, Quaternion.identity, 0.8f);

        string message = LocalizationService.Get("hit_miss");

        if (timePenalty > 0.01f)
        {
            message += "\n" + LocalizationService.Format(
                "hit_bad_time",
                FormatSeconds(timePenalty)
            );
        }

        ShowFloatingText(
            message,
            worldPos,
            new Color(0.8f, 0.8f, 0.85f, 1f),
            0.95f
        );

        PlaySfx(missClip, 0.85f);
        Shake(0.12f, 0.12f);
    }

    // ============================================================
    // Bonus zone in endless
    // ============================================================

    public void PlayBonus(Vector3 worldPos, float seconds, bool perfect)
    {
        GameObject burst = bonusBurstPrefab != null ? bonusBurstPrefab : successBurstPrefab;
        AudioClip clip = bonusClip != null ? bonusClip : successClip;

        SpawnParticle(burst, worldPos, Quaternion.identity, perfect ? 1.1f : 1f);

        string key = perfect
            ? "endless_bonus_perfect"
            : "endless_bonus_normal";

        string message = LocalizationService.Format(
            key,
            FormatSeconds(seconds)
        );

        Color bonusColor = perfect
            ? new Color(0.55f, 0.95f, 1f, 1f)
            : new Color(0.35f, 0.8f, 1f, 1f);

        ShowFloatingText(
            message,
            worldPos,
            bonusColor,
            perfect ? 1.1f : 1f
        );

        PlaySfx(clip, perfect ? 1f : 0.9f);
        Shake(perfect ? 0.12f : 0.08f, perfect ? 0.12f : 0.1f);
    }

    // ============================================================
    // Win / Lose / Revive
    // ============================================================

    public void PlayWin(Vector3 worldPos)
    {
        SpawnParticle(winBurstPrefab, worldPos, Quaternion.identity, 1.8f);

        ShowFloatingText(
            LocalizationService.Get("win_title"),
            worldPos,
            new Color(0.35f, 1f, 0.55f, 1f),
            1.25f
        );

        PlaySfx(winClip, 1f);
        Shake(0.12f, 0.18f);
    }

    public void PlayLose(Vector3 worldPos)
    {
        SpawnParticle(loseBurstPrefab, worldPos, Quaternion.identity, 1.2f);

        ShowFloatingText(
            LocalizationService.Get("lose_title"),
            worldPos,
            new Color(1f, 0.35f, 0.35f, 1f),
            1.15f
        );

        PlaySfx(loseClip, 0.95f);
        Shake(0.2f, 0.22f);
    }

    public void PlayRevive(Vector3 worldPos)
    {
        SpawnParticle(successBurstPrefab, worldPos, Quaternion.identity, 1.1f);

        ShowFloatingText(
            LocalizationService.Get("revive"),
            worldPos,
            new Color(0.35f, 0.95f, 1f, 1f),
            1.15f
        );

        PlaySfx(perfectClip, 0.95f);
        Shake(0.12f, 0.14f);
    }

    public void PlayUiClick()
    {
        PlaySfx(uiClickClip, 0.7f);
    }

    // ============================================================
    // Helpers
    // ============================================================

    private static string FormatSeconds(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);

        // 3.0 -> "3"
        // 1.5 -> "1.5"
        // 0.25 -> "0.3"? Нет, "0.#" даст "0.3" только если округлит.
        // Для игровых значений лучше использовать один знак после запятой.
        return seconds.ToString("0.#", CultureInfo.InvariantCulture);
    }

    public float PlayUiClickAndGetLength()
    {
        return PlaySfxAndGetLength(uiClickClip, 0.7f);
    }

    private float PlaySfxAndGetLength(AudioClip clip, float volumeMultiplier = 1f)
    {
        if (clip == null || sfxSource == null)
            return 0f;

        if (!IsSfxEnabled())
            return 0f;

        if (!sfxSource.enabled)
            sfxSource.enabled = true;

        AudioListener.volume = 1f;

        sfxSource.pitch = Random.Range(0.95f, 1.06f);
        sfxSource.volume = Mathf.Clamp01(sfxVolume * volumeMultiplier);
        sfxSource.PlayOneShot(clip);

        return clip.length;
    }

    public void Shake(float magnitude, float duration)
    {
        if (!useCameraShake || mainCamera == null)
            return;

        magnitude = Mathf.Clamp(magnitude, 0f, maxShakeMagnitude);
        duration = Mathf.Max(0.01f, duration);

        if (duration >= shakeTimer)
        {
            shakeDuration = duration;
            shakeTimer = duration;
            shakeMagnitude = magnitude;
        }
        else
        {
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
        }
    }

    private void CacheCameraPosition()
    {
        if (mainCamera == null)
            return;

        cameraOriginalPosition = mainCamera.transform.localPosition;
        cameraPositionCached = true;
    }

    private void UpdateCameraShake()
    {
        if (mainCamera == null)
            return;

        if (!cameraPositionCached)
        {
            CacheCameraPosition();
            return;
        }

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;

            float normalized = shakeDuration > 0f
                ? Mathf.Clamp01(shakeTimer / shakeDuration)
                : 0f;

            float currentMagnitude = shakeMagnitude * normalized;

            Vector3 offset = new Vector3(
                Random.Range(-currentMagnitude, currentMagnitude),
                Random.Range(-currentMagnitude, currentMagnitude),
                0f
            );

            mainCamera.transform.localPosition = cameraOriginalPosition + offset;

            if (shakeTimer <= 0f)
            {
                mainCamera.transform.localPosition = cameraOriginalPosition;
                shakeMagnitude = 0f;
                shakeDuration = 0f;
            }
        }
    }

    private void PlaySfx(AudioClip clip, float volumeMultiplier = 1f)
    {
        if (clip == null || sfxSource == null)
            return;

        if (!IsSfxEnabled())
            return;

        sfxSource.pitch = Random.Range(0.95f, 1.06f);
        sfxSource.volume = Mathf.Clamp01(sfxVolume * volumeMultiplier);
        sfxSource.PlayOneShot(clip);
    }

    private bool IsSfxEnabled()
    {
        if (!SaveService.IsLoaded || SaveService.Data == null)
            return true;

        return SaveService.Data.sfxEnabled;
    }

    private void SpawnParticle(GameObject prefab, Vector3 position, Quaternion rotation, float delay)
    {
        if (prefab == null)
            return;

        GameObject instance = GetFromPool(prefab);
        if (instance == null)
            return;

        instance.transform.SetPositionAndRotation(position, rotation);

        ParticleSystem[] systems = instance.GetComponentsInChildren<ParticleSystem>(true);

        for (int i = 0; i < systems.Length; i++)
        {
            systems[i].Clear();
            systems[i].Play();
        }

        StartCoroutine(ReleaseAfterTime(instance, prefab, delay));
    }

    private IEnumerator ReleaseAfterTime(GameObject instance, GameObject prefab, float delay)
    {
        yield return new WaitForSeconds(delay);
        Release(instance, prefab);
    }

    private void ShowFloatingText(string text, Vector3 worldPos, Color color, float scaleMultiplier)
    {
        if (string.IsNullOrEmpty(text))
            return;

        if (floatingTextPrefab == null || floatingTextRoot == null || mainCamera == null)
            return;

        GameObject instance = GetFromPool(floatingTextPrefab);
        if (instance == null)
            return;

        instance.transform.SetParent(floatingTextRoot, false);

        RectTransform rect = instance.GetComponent<RectTransform>();
        if (rect == null)
        {
            Release(instance, floatingTextPrefab);
            return;
        }

        Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);

        if (screenPos.z < 0f)
        {
            Release(instance, floatingTextPrefab);
            return;
        }

        Camera uiCamera = null;

        if (uiCanvas != null && uiCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCamera = uiCanvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                floatingTextRoot,
                screenPos,
                uiCamera,
                out Vector2 localPoint))
        {
            Release(instance, floatingTextPrefab);
            return;
        }

        rect.sizeDelta = floatingTextSize;
        rect.localScale = Vector3.one * Mathf.Max(0.1f, scaleMultiplier);
        rect.anchoredPosition = localPoint;

        TMP_Text tmpText = instance.GetComponentInChildren<TMP_Text>(true);

        if (tmpText != null)
        {
            tmpText.text = text;
            tmpText.color = color;
            tmpText.alignment = TextAlignmentOptions.Center;
            tmpText.raycastTarget = false;
        }

        CanvasGroup canvasGroup = instance.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = instance.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        instance.SetActive(true);

        StartCoroutine(
            FloatingTextRoutine(
                instance,
                rect,
                canvasGroup,
                floatingTextLifetime,
                floatingTextRise * Mathf.Max(0.1f, scaleMultiplier)
            )
        );
    }

    private IEnumerator FloatingTextRoutine(
        GameObject instance,
        RectTransform rect,
        CanvasGroup canvasGroup,
        float lifetime,
        float rise)
    {
        float timer = 0f;
        Vector2 startPosition = rect.anchoredPosition;

        while (timer < lifetime)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / lifetime);

            rect.anchoredPosition = startPosition + Vector2.up * rise * t;

            if (canvasGroup != null)
                canvasGroup.alpha = 1f - t;

            yield return null;
        }

        Release(instance, floatingTextPrefab);
    }

    private GameObject GetFromPool(GameObject prefab)
    {
        if (prefab == null)
            return null;

        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            pools[prefab] = queue;
        }

        GameObject instance;

        if (queue.Count > 0)
        {
            instance = queue.Dequeue();
        }
        else
        {
            instance = Instantiate(prefab);
            instance.name = prefab.name + " [Pooled]";
        }

        instance.SetActive(true);
        return instance;
    }

    private void Release(GameObject instance, GameObject prefab)
    {
        if (instance == null)
            return;

        instance.SetActive(false);

        if (prefab != null && pools.TryGetValue(prefab, out Queue<GameObject> queue))
            queue.Enqueue(instance);
        else
            Destroy(instance);
    }
}