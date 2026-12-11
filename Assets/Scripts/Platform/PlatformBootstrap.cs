using System;
using System.Collections.Generic;
using UnityEngine;

public class PlatformBootstrap : MonoBehaviour
{
    public static PlatformBootstrap Instance { get; private set; }

    public static IPlatformService Platform => Instance != null ? Instance.platform : null;

    public static bool IsSavesReady =>
        Instance != null &&
        Instance.platform != null &&
        Instance.platform.IsSavesReady;

    public static bool IsPlatformReady =>
        Instance != null &&
        Instance.platform != null &&
        Instance.platform.IsInitialized;

    [Header("Settings")]
    [SerializeField] private bool dontDestroyOnLoad = true;
    [SerializeField] private bool autoInitialize = true;
    [SerializeField] private bool blockWebGLContextMenu = true;

    [Tooltip("Если в PYG включён Auto Pause Game, оставь true. Если паузу звука делает только твой AudioFocusManager — поставь false.")]
    [SerializeField] private bool usePluginAutoPause = true;

    private IPlatformService platform;

    private bool initializing;
    private bool initialized;
    private bool gameReadyNotified;
    private bool savesReadyNotified;

    private readonly List<Action<bool>> initializationCallbacks = new List<Action<bool>>();

    public event Action<bool> OnInitialized;
    public event Action OnGameReadyNotified;
    public event Action OnSavesReady;

    public static void GameplayStart()
    {
        Platform?.GameplayStart();
    }

    public static void GameplayStop()
    {
        Platform?.GameplayStop();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (dontDestroyOnLoad && transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        AudioFocusManager.ManualControlEnabled = !usePluginAutoPause;
#else
        _ = usePluginAutoPause;
#endif

        if (blockWebGLContextMenu)
        {
            WebGLContextMenuBlocker.Disable();
        }

        if (autoInitialize)
        {
            Initialize();
        }
    }

    private void Update()
    {
        if (savesReadyNotified || platform == null || !platform.IsSavesReady)
            return;

        savesReadyNotified = true;
        OnSavesReady?.Invoke();
    }

    public void Initialize(Action<bool> onComplete = null)
    {
        if (initialized)
        {
            onComplete?.Invoke(true);
            return;
        }

        if (onComplete != null)
        {
            initializationCallbacks.Add(onComplete);
        }

        if (initializing)
        {
            return;
        }

        initializing = true;

        platform = CreatePlatformService();

        if (platform == null)
        {
            initializing = false;
            initialized = false;

            CompleteInitialization(false);
            return;
        }

        platform.Initialize(success =>
        {
            initializing = false;
            initialized = success;

            CompleteInitialization(success);
        });
    }

    public void NotifyGameReady()
    {
        if (gameReadyNotified)
        {
            return;
        }

        if (!initialized)
        {
            Debug.LogWarning("Platform is not initialized yet. Trying to initialize before Game Ready.");

            Initialize(success =>
            {
                if (success)
                {
                    SendGameReady();
                }
                else
                {
                    Debug.LogError("Platform initialization failed. Cannot send Game Ready.");
                }
            });

            return;
        }

        SendGameReady();
    }

    private void SendGameReady()
    {
        if (gameReadyNotified)
        {
            return;
        }

        if (platform == null)
        {
            Debug.LogError("Platform service is null. Cannot send Game Ready.");
            return;
        }

        platform.NotifyGameReady();
        gameReadyNotified = true;
        OnGameReadyNotified?.Invoke();
    }

    private void CompleteInitialization(bool success)
    {
        var callbacks = initializationCallbacks.ToArray();
        initializationCallbacks.Clear();

        foreach (var callback in callbacks)
        {
            callback?.Invoke(success);
        }

        OnInitialized?.Invoke(success);
    }

    private IPlatformService CreatePlatformService()
    {
#if UNITY_EDITOR || !UNITY_WEBGL
        return new MockPlatformService();
#else
        var serviceGo = new GameObject(nameof(YandexGamesPlatformService));
        DontDestroyOnLoad(serviceGo);
        return serviceGo.AddComponent<YandexGamesPlatformService>();
#endif
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}