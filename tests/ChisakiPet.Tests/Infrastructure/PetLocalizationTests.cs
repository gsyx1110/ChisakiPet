using ChisakiPet.App.Infrastructure;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class PetLocalizationTests
{
    [Theory]
    [InlineData("zh-CN", "宠物设置")]
    [InlineData("en-US", "Pet settings")]
    public void CommandUsesTheRequestedLanguage(string language, string expected)
    {
        Assert.Equal(expected, PetLocalization.Command(PetCommand.PetSettings, language));
    }

    [Fact]
    public void CommandsUseThePetName()
    {
        Assert.Equal("与小宠互动", PetLocalization.Command(PetCommand.Interact, "zh-CN", "小宠"));
        Assert.Equal("Interact with Mochi", PetLocalization.Command(PetCommand.Interact, "en-US", "Mochi"));
    }

    [Theory]
    [InlineData("zh-CN", true)]
    [InlineData("zh-TW", true)]
    [InlineData("en-US", false)]
    public void ChineseDetectionSupportsChineseLocales(string language, bool expected)
    {
        Assert.Equal(expected, PetLocalization.IsChinese(language));
    }
}
