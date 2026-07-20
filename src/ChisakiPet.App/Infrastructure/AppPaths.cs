using System.IO;

namespace ChisakiPet.App.Infrastructure;

public static class AppPaths
{
    public static string SettingsDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ChisakiPet");
}
