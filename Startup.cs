using Microsoft.Win32;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;

namespace SwipeHop;

/// <summary>Starting with Windows: a Run key for the zip, a startup task for the Store package, whose registry writes stay private.</summary>
static class Startup
{
    const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    const string Argument = "--startup";
    const string TaskId = "SwipeHop"; // As in package/AppxManifest.xml.

    /// <summary>Whether this is the Store version. Not taken from the package identity, which a zip copy inherits when a Store app starts it.</summary>
    public static readonly bool IsPackaged = File.Exists(Path.Combine(AppContext.BaseDirectory, "AppxManifest.xml"));

    static readonly string Command = $"\"{Environment.ProcessPath}\" {Argument}";

    public static bool IsAtSignIn(string[] args) => IsPackaged
        ? AppInstance.GetActivatedEventArgs()?.Kind == ActivationKind.StartupTask
        : args.Contains(Argument);

    public static bool IsEnabled
    {
        get
        {
            if (IsPackaged) return IsOn(Wait(async () => (await StartupTask.GetAsync(TaskId)).State));
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            // It may point to an older copy in another folder; TrySet then moves it to this one.
            return key?.GetValue("SwipeHop") is string;
        }
    }

    /// <summary>False if Windows refused, because the user turned SwipeHop off in Windows' own startup list.</summary>
    public static bool TrySet(bool enabled)
    {
        if (IsPackaged)
        {
            return Wait(async () =>
            {
                var task = await StartupTask.GetAsync(TaskId);
                if (enabled) return IsOn(await task.RequestEnableAsync());
                task.Disable();
                return true;
            });
        }
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue("SwipeHop", Command);
        else key.DeleteValue("SwipeHop", throwOnMissingValue: false);
        return true;
    }

    static bool IsOn(StartupTaskState state) => state is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;

    // Off the UI thread, which would otherwise wait for itself.
    static T Wait<T>(Func<Task<T>> work) => Task.Run(work).GetAwaiter().GetResult();
}
