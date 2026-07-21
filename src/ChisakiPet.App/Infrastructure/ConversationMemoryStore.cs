using System.IO;
using System.Text.Json;
using ChisakiPet.App.Models;

namespace ChisakiPet.App.Infrastructure;

public sealed class ConversationMemoryStore
{
    public const int MaxContextTokens = 500_000;
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ConversationMemoryStore() : this(AppPaths.SettingsDirectory)
    {
    }

    public ConversationMemoryStore(string directory)
    {
        _path = Path.Combine(directory, "conversation-memory.json");
    }

    public async Task<IReadOnlyList<ChatMessage>> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_path)) return [];
            await using var stream = File.OpenRead(_path);
            var messages = await JsonSerializer.DeserializeAsync<List<ChatMessage>>(stream,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return messages ?? [];
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(IReadOnlyList<ChatMessage> messages,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var directory = Path.GetDirectoryName(_path)!;
            Directory.CreateDirectory(directory);
            var temporaryPath = _path + ".tmp";
            try
            {
                await using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write,
                                 FileShare.None, 4096, useAsync: true))
                {
                    await JsonSerializer.SerializeAsync(stream, messages, cancellationToken: cancellationToken)
                        .ConfigureAwait(false);
                    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                }
                File.Move(temporaryPath, _path, true);
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (File.Exists(_path)) File.Delete(_path);
        }
        finally
        {
            _gate.Release();
        }
    }

    public static IReadOnlyList<ChatMessage> TrimToTokenBudget(
        IReadOnlyList<ChatMessage> messages, int tokenBudget)
    {
        if (tokenBudget <= 0 || messages.Count == 0) return [];

        var retained = new List<ChatMessage>();
        var used = 0;
        for (var index = messages.Count - 1; index >= 0; index--)
        {
            var cost = EstimateTokens(messages[index]);
            if (used + cost > tokenBudget) break;
            retained.Add(messages[index]);
            used += cost;
        }
        retained.Reverse();
        if (retained.Count > 1 && retained[0].Role == "assistant") retained.RemoveAt(0);
        return retained;
    }

    public static int EstimateTokens(ChatMessage message)
    {
        var cjk = 0;
        var other = 0;
        foreach (var character in message.Content)
        {
            if (character is >= '\u3400' and <= '\u9fff') cjk++;
            else other++;
        }
        return 4 + cjk + (int)Math.Ceiling(other / 4d);
    }
}
