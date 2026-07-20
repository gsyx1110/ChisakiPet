using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Animation;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class CodexHatchPetImporterTests
{
    [Fact]
    public void Copies_valid_atlas_atomically_and_replaces_existing_file()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()); Directory.CreateDirectory(root);
        var source = Path.Combine(root, "source.webp"); var destination = Path.Combine(root, "Assets", "spritesheet.webp");
        File.WriteAllBytes(source, [1, 2, 3]);
        var importer = new CodexHatchPetImporter(source, destination, new AcceptingDecoder());
        importer.ImportDefault();
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(destination));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(destination)!, "*.tmp"));
    }

    [Fact] public void Missing_source_fails_clearly() => Assert.Throws<FileNotFoundException>(() =>
        new CodexHatchPetImporter("missing", Path.GetTempFileName(), new AcceptingDecoder()).ImportDefault());

    [Fact] public void Invalid_atlas_does_not_overwrite_existing() {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()); Directory.CreateDirectory(root);
        var source = Path.Combine(root, "source"); var destination = Path.Combine(root, "dest");
        File.WriteAllText(source, "bad"); File.WriteAllText(destination, "old");
        Assert.Throws<InvalidDataException>(() => new CodexHatchPetImporter(source, destination, new RejectingDecoder()).ImportDefault());
        Assert.Equal("old", File.ReadAllText(destination));
    }

    [Fact]
    public void Invalid_existing_atlas_is_ignored_on_startup()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(root);
        var destination = Path.Combine(root, "spritesheet.webp");
        File.WriteAllText(destination, "bad");

        var importer = new CodexHatchPetImporter("missing", destination, new RejectingDecoder());

        Assert.Null(importer.ExistingImportedAtlasPath);
    }

    private sealed class AcceptingDecoder : IAtlasDecoder { public void Validate(Stream stream) { } }
    private sealed class RejectingDecoder : IAtlasDecoder { public void Validate(Stream stream) => throw new InvalidDataException("invalid atlas"); }
}
