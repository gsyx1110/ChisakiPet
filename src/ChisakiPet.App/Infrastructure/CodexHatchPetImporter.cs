using System.IO;
using ChisakiPet.App.Animation;

namespace ChisakiPet.App.Infrastructure;

public sealed class CodexHatchPetImporter
{
    public const string DefaultSourceRelativePath = "Documents/Playground/hatch-pet-chisaki/final/spritesheet.webp";
    private readonly string _sourcePath; private readonly string _destinationPath; private readonly IAtlasDecoder _decoder;

    public CodexHatchPetImporter(string? sourcePath = null, string? destinationPath = null, IAtlasDecoder? decoder = null)
    {
        _sourcePath = sourcePath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), DefaultSourceRelativePath.Replace('/', Path.DirectorySeparatorChar));
        _destinationPath = destinationPath ?? ResolveDestination(); _decoder = decoder ?? new AtlasDecoder();
    }

    public string DestinationPath => _destinationPath;
    public string? ExistingImportedAtlasPath => FindValidAtlas(_destinationPath)
        ?? FindValidAtlas(GetFallbackPath());

    private string? FindValidAtlas(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            using var stream = File.OpenRead(path);
            _decoder.Validate(stream);
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
    }
    public string ImportDefault()
    {
        if (!File.Exists(_sourcePath)) throw new FileNotFoundException($"Codex Hatch Pet atlas was not found: {_sourcePath}", _sourcePath);
        try
        {
            using (var stream = File.OpenRead(_sourcePath)) _decoder.Validate(stream);
            try
            {
                CopyAtomically(_destinationPath);
                return _destinationPath;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                var fallback = GetFallbackPath();
                if (string.Equals(fallback, _destinationPath, StringComparison.OrdinalIgnoreCase)) throw;
                CopyAtomically(fallback);
                return fallback;
            }
        }
        catch (InvalidDataException) { throw; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { throw new IOException($"Could not import Codex Hatch Pet atlas to {_destinationPath}.", ex); }
    }

    private static string GetFallbackPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ChisakiPet", "Assets", "spritesheet.webp");

    private void CopyAtomically(string destination)
    {
        var directory = Path.GetDirectoryName(destination) ?? throw new InvalidOperationException("Destination directory unavailable.");
        Directory.CreateDirectory(directory);
        var temp = destination + ".tmp-" + Guid.NewGuid().ToString("N");
        try { File.Copy(_sourcePath, temp, true); File.Move(temp, destination, true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public Task<string> ImportDefaultAsync(CancellationToken cancellationToken = default) => Task.Run(ImportDefault, cancellationToken);

    private static string ResolveDestination()
    {
        var exe = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(exe)) return Path.Combine(Path.GetDirectoryName(exe)!, "Assets", "spritesheet.webp");
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChisakiPet", "Assets", "spritesheet.webp");
    }
}
