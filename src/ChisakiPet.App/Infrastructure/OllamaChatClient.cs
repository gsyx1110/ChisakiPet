using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using ChisakiPet.App.Models;

namespace ChisakiPet.App.Infrastructure;

public sealed class OllamaChatClient
{
    public const string DefaultModel = "qwen3:0.6b";
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://127.0.0.1:11434/"),
        Timeout = TimeSpan.FromSeconds(30)
    };

    public async Task<string?> TryCompleteAsync(IReadOnlyList<ChatMessage> conversation,
        string petName, string personality, CancellationToken cancellationToken = default)
    {
        var messages = new List<object>
        {
            new { role = "system", content = $"你是桌面伙伴{petName}。性格：{personality}。自然、简短地回复用户，不声称自己是真人，不编造记忆。" }
        };
        messages.AddRange(ConversationMemoryStore.TrimToTokenBudget(conversation, 16_000)
            .Select(message => (object)new { role = message.Role, content = message.Content }));

        try
        {
            using var response = await HttpClient.PostAsJsonAsync("api/chat", new
            {
                model = DefaultModel,
                messages,
                stream = false,
                think = false,
                options = new { temperature = 0.7, num_predict = 256 }
            }, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            var content = document.RootElement.GetProperty("message").GetProperty("content").GetString();
            return string.IsNullOrWhiteSpace(content) ? null : content.Trim();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }
}
