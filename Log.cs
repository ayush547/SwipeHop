namespace SwipeHop;

static class Log
{
    public static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "swipehop.log");

    static readonly StreamWriter? Writer = Create();

    public static void Write(string message)
    {
        try { Writer?.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {message}"); }
        catch (IOException) { } // A full disk must not stop swipes from working.
    }

    static StreamWriter? Create()
    {
        try { return new StreamWriter(FilePath) { AutoFlush = true }; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
}
