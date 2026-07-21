using System.IO;
using System.Text;

namespace ChisakiPet.App.Infrastructure;

public static class CrashLog
{
    public static string Path => System.IO.Path.Combine(AppPaths.SettingsDirectory, "crash.log");

    public static void Write(Exception exception, string source)
    {
        ArgumentNullException.ThrowIfNull(exception);
        try
        {
            Directory.CreateDirectory(AppPaths.SettingsDirectory);
            var entry = new StringBuilder()
                .AppendLine($"[{DateTimeOffset.Now:O}] {source}")
                .AppendLine(exception.ToString())
                .AppendLine(new string('-', 72))
                .ToString();
            File.AppendAllText(Path, entry);
        }
        catch (Exception logException) when (logException is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine(logException);
        }
    }
}
