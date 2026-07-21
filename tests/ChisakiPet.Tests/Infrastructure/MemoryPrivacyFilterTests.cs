using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Models;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class MemoryPrivacyFilterTests
{
    [Theory]
    [InlineData("api_key: secret-value", "api_key[已隐藏]")]
    [InlineData("密码：abc123", "密码[已隐藏]")]
    [InlineData("身份证 11010519491231002X", "身份证 [身份证号已隐藏]")]
    [InlineData("银行卡 6222 0202 0123 4567 890", "银行卡 [银行卡号已隐藏]")]
    public void Sensitive_values_are_removed_before_persistence(string input, string expected) =>
        Assert.Equal(expected, MemoryPrivacyFilter.Sanitize(input));

    [Fact]
    public void Sanitizing_messages_preserves_roles_and_does_not_mutate_source()
    {
        var original = new[] { new ChatMessage("user", "token=secret") };
        var sanitized = MemoryPrivacyFilter.Sanitize(original);

        Assert.Equal("token[已隐藏]", sanitized[0].Content);
        Assert.Equal("token=secret", original[0].Content);
        Assert.Equal(original[0].Role, sanitized[0].Role);
    }
}
