using UnityEngine;

public static class InterstitialScheduler
{
    public static float MinIntervalSeconds = 40f;

    private static float sessionStartRealtime = -1f;
    private static float lastAttemptRealtime = -1f;

    public static bool InProgress { get; private set; }

    private static float Now => Time.realtimeSinceStartup;

    public static bool CanShow()
    {
        if (InProgress)
            return false;

        if (sessionStartRealtime < 0f)
            sessionStartRealtime = Now;

        float reference = lastAttemptRealtime < 0f
            ? sessionStartRealtime
            : lastAttemptRealtime;

        return Now - reference >= MinIntervalSeconds;
    }

    public static void Begin()
    {
        InProgress = true;
    }

    public static void MarkAttempted()
    {
        lastAttemptRealtime = Now;
    }

    public static void Complete()
    {
        InProgress = false;
    }

    public static void Cancel()
    {
        InProgress = false;
    }
}