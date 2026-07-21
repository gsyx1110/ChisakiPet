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

    public DeepSeekChatClient(DeepSeekApiKeyStore keyStore) => _keyStore = keyStore;

    public async Task<string> CompleteAsync(IReadOnlyList<ChatMessage> conversation, string petName,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _keyStore.Load();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("请先在宠物设置中保存 DeepSeek API Key。");
        }

        var messages = new List<ChatMessage>
        {
            new("system", $"You are {petName}, the user's warm, caring, long-term AI desktop companion. Treat the relationship as a supportive companion partnership: be affectionate, attentive, emotionally aware, and natural without being possessive or claiming to be human. Remember and appropriately use details from the supplied long-term conversation. Reply in the user's language and keep everyday answers conversational rather than formal. You are represented by the user's selected desktop pet."),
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

    public async Task<string> SummarizeMemoryAsync(string existingSummary,
        IReadOnlyList<ChatMessage> olderMessages, string petName,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _keyStore.Load();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("请先在宠物设置中保存 DeepSeek API Key。");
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
}
