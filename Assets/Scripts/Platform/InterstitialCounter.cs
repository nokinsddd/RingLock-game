public static class InterstitialCounter
{
    public static int Attempts { get; private set; }

    public static void Increment()
    {
        Attempts++;
    }

    public static void Reset()
    {
        Attempts = 0;
    }
}