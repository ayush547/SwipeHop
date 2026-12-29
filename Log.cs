namespace SwipeHop;

/// <summary>Diagnostics kept on this PC only: a current and a previous file, at most 1 MB together.</summary>
static class Log
{
    const long MaxBytes = 512 * 1024;

    // Other apps, such as Notepad, can't see what the Store package writes to the usual folder.
    public static readonly string FilePath = Path.Combine(Startup.IsPackaged
        ? Windows.Storage.ApplicationData.Current.LocalFolder.Path
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SwipeHop"), "swipehop.log");

    static StreamWriter? _writer = Open();

    public static void Write(string message)
    {
        try
        {
            if (_writer?.BaseStream.Length > MaxBytes)
            {
                _writer.Dispose();
                _writer = null; // If the swap below fails, stop logging rather than grow past the limit.
                File.Move(FilePath, Path.ChangeExtension(FilePath, ".previous.log"), overwrite: true);
                _writer = Open();
            }
            _writer?.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // Swipes must work without a log.
    }

    static StreamWriter? Open()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            return new StreamWriter(FilePath, append: true) { AutoFlush = true };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
}
