using UnityEngine;

#if UNITY_WEBGL && !UNITY_EDITOR
using YG;
#endif

public static class YandexSdkWatcher
{
    public static bool DataReceived;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        YG2.onGetSDKData += OnGetSDKData;
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private static void OnGetSDKData()
    {
        DataReceived = true;
        Debug.Log($"[{Time.realtimeSinceStartup:F2}] YandexSdkWatcher: onGetSDKData received early.");
    }
#endif
}