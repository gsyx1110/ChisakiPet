using System.Text.RegularExpressions;
using ChisakiPet.App.Models;

namespace ChisakiPet.App.Infrastructure;

public static partial class MemoryPrivacyFilter
{
    public static IReadOnlyList<ChatMessage> Sanitize(IEnumerable<ChatMessage> messages) =>
        messages.Select(message => message with { Content = Sanitize(message.Content) }).ToArray();

    public static string Sanitize(string content)
    {
        if (string.IsNullOrEmpty(content)) return content;
        var sanitized = SecretAssignment().Replace(content, "$1[已隐藏]");
        sanitized = ChineseId().Replace(sanitized, "[身份证号已隐藏]");
        return BankCard().Replace(sanitized, "[银行卡号已隐藏]");
    }

    [GeneratedRegex(@"(?i)\b(api[_ -]?key|token|password|密码)\s*[:=：]\s*\S+")]
    private static partial Regex SecretAssignment();

    [GeneratedRegex(@"(?<!\d)\d{17}[0-9Xx](?!\d)")]
    private static partial Regex ChineseId();

    [GeneratedRegex(@"(?<!\d)(?:\d[ -]?){15,18}\d(?!\d)")]
    private static partial Regex BankCard();
}
