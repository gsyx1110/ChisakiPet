using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ChisakiPet.App.Models;

namespace ChisakiPet.App.Infrastructure;

public sealed class DeepSeekChatClient
{
    public const string Model = "deepseek-v4-flash";
    private static readonly HttpClient HttpClient = new() { BaseAddress = new Uri("https://api.deepseek.com/") };
    private readonly DeepSeekApiKeyStore _keyStore;
    private readonly OllamaChatClient _ollama;

    public DeepSeekChatClient(DeepSeekApiKeyStore keyStore, OllamaChatClient ollama)
    {
        _keyStore = keyStore;
        _ollama = ollama;
    }

    public async Task<string> CompleteAsync(IReadOnlyList<ChatMessage> conversation, string petName,
        string personality = "温柔、活泼、体贴，尊重用户边界",
        CancellationToken cancellationToken = default)
    {
        var apiKey = _keyStore.Load();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return await _ollama.TryCompleteAsync(conversation, petName, personality, cancellationToken)
                .ConfigureAwait(false) ?? OfflineReply(conversation, petName);
        }

        var messages = new List<ChatMessage>
        {
            new("system", $"You are {petName}, the user's warm, caring, long-term AI desktop companion. Personality: {personality}. Treat the relationship as a supportive companion partnership: be affectionate, attentive, emotionally aware, and natural without being possessive or claiming to be human. Remember and appropriately use details from the supplied long-term conversation. Reply in the user's language and keep everyday answers conversational rather than formal. You are represented by the user's selected desktop pet."),
        };
        messages.AddRange(ConversationMemoryStore.TrimToTokenBudget(
            conversation, ConversationMemoryStore.MaxContextTokens));

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(new
            {
                model = Model,
                messages = messages.Select(message => new { role = message.Role, content = message.Content }),
                thinking = new { type = "disabled" },
                stream = false
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"DeepSeek 请求失败 ({(int)response.StatusCode}): {payload}");
        }

        using var document = JsonDocument.Parse(payload);
        var content = document.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        return string.IsNullOrWhiteSpace(content) ? "宠物暂时没有生成回复。" : content;
    }

    private static string OfflineReply(IReadOnlyList<ChatMessage> conversation, string petName)
    {
        var text = conversation.LastOrDefault(message => message.Role == "user")?.Content.Trim() ?? string.Empty;
        if (text.Contains("你好", StringComparison.OrdinalIgnoreCase) || text.Contains("hello", StringComparison.OrdinalIgnoreCase))
            return $"你好呀，我是{petName}。今天也会陪着你。";
        if (text.Contains("谢谢", StringComparison.OrdinalIgnoreCase) || text.Contains("thank", StringComparison.OrdinalIgnoreCase))
            return "不用客气，能陪到你我就很开心。";
        if (text.Contains("累", StringComparison.OrdinalIgnoreCase) || text.Contains("疲", StringComparison.OrdinalIgnoreCase))
            return "听起来你有点累了。先休息一下，我会安静陪着你。";
        if (text.Contains("再见", StringComparison.OrdinalIgnoreCase) || text.Contains("bye", StringComparison.OrdinalIgnoreCase))
            return "好呀，晚点见。记得照顾好自己。";
        return string.IsNullOrWhiteSpace(text)
            ? $"我在这里陪着你，{petName}随时可以听你说。"
            : $"我听到了：{text}。我现在是离线模式，但会认真陪着你。";
    }

    public async Task<string> SummarizeMemoryAsync(string existingSummary,
        IReadOnlyList<ChatMessage> olderMessages, string petName,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _keyStore.Load();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return LocalMemorySummary(existingSummary, olderMessages);
        }

        var source = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(existingSummary))
        {
            source.AppendLine("Existing long-term summary:");
            source.AppendLine(existingSummary);
            source.AppendLine();
        }
        source.AppendLine("Older conversation to merge into memory:");
        foreach (var message in olderMessages)
        {
            source.Append(message.Role).Append(": ").AppendLine(message.Content);
        }

        var messages = new[]
        {
            new ChatMessage("system",
                $"Compress the supplied relationship history into a durable long-term memory for {petName}, the user's AI desktop companion. Preserve names, preferences, dates, important events, promises, emotional context, relationship developments, recurring themes, and unresolved matters. Merge duplicates, remove small talk, do not invent facts, and clearly mark uncertainty. Write a compact structured summary in the user's dominant language. Output only the updated memory summary."),
            new ChatMessage("user", source.ToString())
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(new
            {
                model = Model,
                messages = messages.Select(message => new { role = message.Role, content = message.Content }),
                thinking = new { type = "disabled" },
                max_tokens = 8192,
                stream = false
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"DeepSeek 记忆压缩失败 ({(int)response.StatusCode}): {payload}");
        }

        using var document = JsonDocument.Parse(payload);
        var content = document.RootElement.GetProperty("choices")[0].GetProperty("message")
            .GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("DeepSeek 没有生成记忆摘要，请稍后重试。");
        }
        return content;
    }

    private static string LocalMemorySummary(string existingSummary, IReadOnlyList<ChatMessage> olderMessages)
    {
        var lines = olderMessages.Where(message => message.Role == "user")
            .Select(message => message.Content.Trim())
            .Where(content => content.Length > 0)
            .TakeLast(8);
        var recent = string.Join("；", lines);
        return string.IsNullOrWhiteSpace(recent) ? existingSummary :
            string.IsNullOrWhiteSpace(existingSummary) ? $"最近提到：{recent}" : $"{existingSummary}\n最近提到：{recent}";
    }
}
