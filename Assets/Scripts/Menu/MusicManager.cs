using System.Collections;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    [Header("Music Clips")]
    [Tooltip("Музыка главного меню.")]
    [SerializeField] private AudioClip menuClip;

    [Tooltip("Музыка во время геймплея.")]
    [SerializeField] private AudioClip gameplayClip;

    [Tooltip("Музыка на экране победы.")]
    [SerializeField] private AudioClip winClip;

    [Tooltip("Музыка на экране поражения / game over.")]
    [SerializeField] private AudioClip loseClip;

    [Header("Music Volumes")]
    [SerializeField, Range(0f, 1f)] private float menuVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float gameplayVolume = 0.30f;
    [SerializeField, Range(0f, 1f)] private float winVolume = 0.40f;
    [SerializeField, Range(0f, 1f)] private float loseVolume = 0.35f;

    [Header("Clock Tick")]
    [Tooltip("Звук тиканья часов для геймплея.")]
    [SerializeField] private AudioClip tickClip;

    [SerializeField, Range(0f, 1f)] private float tickVolume = 0.20f;

    [Tooltip(
        "true = tickClip уже является зацикленным эмбиентом с тиканьем.\n" +
        "false = tickClip это один тик, и он будет повторяться каждые Tick Interval секунд."
    )]
    [SerializeField] private bool tickLoop = true;

    [Tooltip("Интервал повтора одного тика, если tickLoop = false.")]
    [SerializeField] private float tickInterval = 1f;

    [Header("Fade")]
    [Tooltip("Длительность плавного появления/исчезновения музыки, сек.")]
    [SerializeField] private float fadeDuration = 0.35f;
    [Header("Loop Behavior")]
    [Tooltip("Зацикливать музыку меню.")]
    [SerializeField] private bool loopMenuMusic = true;

    [Tooltip("Зацикливать музыку геймплея.")]
    [SerializeField] private bool loopGameplayMusic = true;

    [Tooltip("Зацикливать музыку победы. Обычно false — проиграть один раз.")]
    [SerializeField] private bool loopWinMusic = false;

    [Tooltip("Зацикливать музыку поражения. Обычно false — проиграть один раз.")]
    [SerializeField] private bool loopLoseMusic = false;

    private bool desiredMusicLoop = true;
    private bool musicOneShotActive;

    private AudioSource musicSource;
    private AudioSource tickSource;

    private bool musicEnabled = true;
    private bool tickSettingsEnabled = true;
    private bool tickRequested;
    private bool unlocked;

    private AudioClip desiredMusicClip;
    private float desiredMusicVolume;

    private Coroutine musicFadeRoutine;
    private Coroutine tickRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "MusicManager duplicate destroyed: " + gameObject.name +
                ". Surviving instance: " + Instance.gameObject.name +
                " | " + Instance.DebugState()
            );

            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        AudioListener.volume = 1f;

        Debug.Log(
            "MusicManager created: " + gameObject.name +
            " | " + DebugState()
        );

        musicSource = GetComponent<AudioSource>();
        if (musicSource == null)
            musicSource = gameObject.AddComponent<AudioSource>();

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.dopplerLevel = 0f;
        musicSource.volume = 0f;
        musicSource.mute = false;

        tickSource = gameObject.AddComponent<AudioSource>();
        tickSource.playOnAwake = false;
        tickSource.loop = tickLoop;
        tickSource.spatialBlend = 0f;
        tickSource.dopplerLevel = 0f;
        tickSource.volume = 0f;
        tickSource.mute = false;

        if (tickInterval <= 0f)
            tickInterval = 1f;

        if (fadeDuration < 0f)
            fadeDuration = 0f;
    }

    public string DebugState()
    {
        return
            "name=" + gameObject.name +
            ", active=" + gameObject.activeInHierarchy +
            ", root=" + (transform.parent == null) +
            ", parent=" + (transform.parent != null ? transform.parent.name : "null") +
            ", unlocked=" + unlocked +
            ", musicEnabled=" + musicEnabled +
            ", tickEnabled=" + tickSettingsEnabled +
            ", desiredClip=" + (desiredMusicClip != null ? desiredMusicClip.name : "null") +
            ", menuClip=" + (menuClip != null ? menuClip.name : "null") +
            ", gameplayClip=" + (gameplayClip != null ? gameplayClip.name : "null") +
            ", winClip=" + (winClip != null ? winClip.name : "null") +
            ", loseClip=" + (loseClip != null ? loseClip.name : "null") +
            ", tickClip=" + (tickClip != null ? tickClip.name : "null");
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (unlocked)
        {
            CheckOneShotFinished();
            return;
        }

        bool inputDown = Input.GetMouseButtonDown(0);

        if (!inputDown && Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            inputDown = touch.phase == TouchPhase.Began;
        }

        if (inputDown)
        {
            unlocked = true;
            ApplyMusicState();
            ApplyTickState();
        }
    }

    // ============================================================
    // Публичные API
    // ============================================================

    public void SetMusicEnabled(bool value)
    {
        musicEnabled = value;
        ApplyMusicState();
    }

    public void SetTickEnabled(bool value)
    {
        tickSettingsEnabled = value;
        ApplyTickState();
    }

    public void PlayMenu()
    {
        if (menuClip == null)
        {
            Debug.LogWarning("MusicManager.PlayMenu: menuClip == null. Меню будет тихим. " + DebugState());
        }

        SetMusic(menuClip, menuVolume, loopMenuMusic);
        StopTick();
    }

    public void PlayGameplay()
    {
        if (gameplayClip == null)
        {
            Debug.LogWarning("MusicManager.PlayGameplay: gameplayClip == null. " + DebugState());
        }

        SetMusic(gameplayClip, gameplayVolume, loopGameplayMusic);
        StartTick();
    }

    public void PlayWin()
    {
        if (winClip == null)
        {
            Debug.LogWarning("MusicManager.PlayWin: winClip == null. " + DebugState());
        }

        SetMusic(winClip, winVolume, loopWinMusic);
        StopTick();
    }

    public void PlayLose()
    {
        if (loseClip == null)
        {
            Debug.LogWarning("MusicManager.PlayLose: loseClip == null. " + DebugState());
        }

        SetMusic(loseClip, loseVolume, loopLoseMusic);
        StopTick();
    }

    public void StopMusic()
    {
        desiredMusicClip = null;
        desiredMusicVolume = 0f;
        desiredMusicLoop = true;
        musicOneShotActive = false;

        ApplyMusicState();
    }

    public void StartTick()
    {
        tickRequested = true;
        ApplyTickState();
    }

    public void StopTick()
    {
        tickRequested = false;
        ApplyTickState();
    }

    // ============================================================
    // Музыка
    // ============================================================

    private void SetMusic(AudioClip clip, float volume, bool loop)
    {
        desiredMusicClip = clip;
        desiredMusicVolume = Mathf.Clamp01(volume);
        desiredMusicLoop = loop;

        musicOneShotActive = clip != null && !loop;

        ApplyMusicState();
    }

    private void ApplyMusicState()
    {
        if (musicSource == null)
            return;

        bool shouldPlay =
            unlocked &&
            musicEnabled &&
            desiredMusicClip != null &&
            desiredMusicVolume > 0f;

        if (!shouldPlay)
        {
            FadeMusic(0f, true);

            if (!desiredMusicLoop)
                musicOneShotActive = false;

            return;
        }

        if (musicSource.clip != desiredMusicClip)
        {
            musicSource.Stop();
            musicSource.clip = desiredMusicClip;
            musicSource.loop = desiredMusicLoop;
            musicSource.volume = 0f;
            musicSource.Play();

            musicOneShotActive = !desiredMusicLoop;
        }
        else if (!musicSource.isPlaying)
        {
            if (!desiredMusicLoop && !musicOneShotActive)
                return;

            musicSource.volume = 0f;
            musicSource.Play();

            musicOneShotActive = !desiredMusicLoop;
        }

        FadeMusic(desiredMusicVolume, false);
    }

    private void FadeMusic(float volume, bool stopWhenFinished)
    {
        if (musicSource == null)
            return;

        if (fadeDuration <= 0f)
        {
            musicSource.volume = volume;

            if (stopWhenFinished && volume <= 0.001f)
                musicSource.Stop();

            return;
        }

        if (musicFadeRoutine != null)
            StopCoroutine(musicFadeRoutine);

        musicFadeRoutine = StartCoroutine(FadeMusicRoutine(volume, stopWhenFinished));
    }

    private IEnumerator FadeMusicRoutine(float volume, bool stopWhenFinished)
    {
        float from = musicSource.volume;
        float t = 0f;
        float duration = Mathf.Max(0.01f, fadeDuration);

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(from, volume, t / duration);
            yield return null;
        }

        musicSource.volume = volume;

        if (stopWhenFinished && volume <= 0.001f)
            musicSource.Stop();

        musicFadeRoutine = null;
    }

    // ============================================================
    // Тиканье
    // ============================================================

    private void ApplyTickState()
    {
        if (tickSource == null)
            return;

        bool shouldPlay =
            unlocked &&
            tickSettingsEnabled &&
            tickRequested &&
            tickClip != null &&
            tickVolume > 0f;

        if (tickLoop)
        {
            tickSource.loop = true;

            if (shouldPlay)
            {
                if (tickRoutine != null)
                {
                    StopCoroutine(tickRoutine);
                    tickRoutine = null;
                }

                if (tickSource.clip != tickClip)
                {
                    tickSource.Stop();
                    tickSource.clip = tickClip;
                    tickSource.volume = 0f;
                    tickSource.Play();
                }
                else if (!tickSource.isPlaying)
                {
                    tickSource.volume = 0f;
                    tickSource.Play();
                }

                tickSource.volume = tickVolume;
            }
            else
            {
                if (tickSource.isPlaying)
                {
                    tickSource.volume = 0f;
                    tickSource.Stop();
                }

                if (tickRoutine != null)
                {
                    StopCoroutine(tickRoutine);
                    tickRoutine = null;
                }
            }
        }
        else
        {
            tickSource.loop = false;
            tickSource.volume = 1f;

            if (shouldPlay)
            {
                if (tickRoutine == null)
                    tickRoutine = StartCoroutine(TickRepeatRoutine());
            }
            else
            {
                if (tickRoutine != null)
                {
                    StopCoroutine(tickRoutine);
                    tickRoutine = null;
                }

                tickSource.Stop();
            }
        }
    }

    private IEnumerator TickRepeatRoutine()
    {
        while (true)
        {
            if (tickSource != null && tickClip != null && tickSettingsEnabled && tickRequested)
                tickSource.PlayOneShot(tickClip, tickVolume);

            yield return new WaitForSecondsRealtime(tickInterval);
        }
    }

    private void CheckOneShotFinished()
    {
        if (!musicOneShotActive)
            return;

        if (musicSource == null)
            return;

        if (desiredMusicClip == null)
            return;

        if (!musicSource.isPlaying && musicSource.time <= 0.001f)
        {
            musicOneShotActive = false;

            desiredMusicClip = null;
            desiredMusicVolume = 0f;
        }
    }
}