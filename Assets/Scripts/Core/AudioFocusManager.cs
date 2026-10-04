using UnityEngine;

public class AudioFocusManager : MonoBehaviour
{
    public static AudioFocusManager Instance { get; private set; }

    public static bool ManualControlEnabled = true;

    private bool pausedByAd;
    private bool pausedByFocus;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void PauseForAd()
    {
        if (!ManualControlEnabled)
            return;

        pausedByAd = true;
        AudioListener.pause = true;
    }

    public void ResumeAfterAd()
    {
        if (!ManualControlEnabled)
            return;

        pausedByAd = false;

        if (!pausedByFocus)
        {
            AudioListener.pause = false;
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!ManualControlEnabled)
            return;

        if (pauseStatus)
        {
            pausedByFocus = true;
            AudioListener.pause = true;
        }
        else
        {
            pausedByFocus = false;

            if (!pausedByAd)
            {
                AudioListener.pause = false;
            }
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!ManualControlEnabled)
            return;

        if (!hasFocus)
        {
            pausedByFocus = true;
            AudioListener.pause = true;
        }
        else
        {
            pausedByFocus = false;

            if (!pausedByAd)
            {
                AudioListener.pause = false;
            }
        }
    }
}