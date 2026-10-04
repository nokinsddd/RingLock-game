using UnityEngine;

public static class WebGLContextMenuBlocker
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void DisableContextMenu();
#endif

    public static void Disable()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        DisableContextMenu();
#endif
    }
}