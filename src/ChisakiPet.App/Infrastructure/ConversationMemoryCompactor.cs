using ChisakiPet.App.Models;

namespace ChisakiPet.App.Infrastructure;

public sealed class ConversationMemoryCompactor
{
    public const int RecentContextTargetTokens = 350_000;
    public const string SummaryPrefix = "[Long-term companion memory summary]\n";
    private readonly DeepSeekChatClient _client;

    public ConversationMemoryCompactor(DeepSeekChatClient client) => _client = client;

    public bool NeedsCompaction(IReadOnlyList<ChatMessage> messages) =>
        messages.Sum(ConversationMemoryStore.EstimateTokens) > ConversationMemoryStore.MaxContextTokens;

    public async Task<bool> CompactIfNeededAsync(List<ChatMessage> messages, string petName,
        CancellationToken cancellationToken = default)
    {
        var plan = CreatePlan(messages);
        if (plan is null) return false;

        var summary = await _client.SummarizeMemoryAsync(
            plan.ExistingSummary, plan.MessagesToSummarize, petName, cancellationToken);
        messages.Clear();
        messages.Add(new ChatMessage("system", SummaryPrefix + summary.Trim()));
        messages.AddRange(plan.RecentMessages);
        return true;
    }

    public static MemoryCompactionPlan? CreatePlan(IReadOnlyList<ChatMessage> messages)
    {
        if (messages.Sum(ConversationMemoryStore.EstimateTokens) <=
            ConversationMemoryStore.MaxContextTokens) return null;

        var existingSummary = messages.FirstOrDefault(IsSummaryMessage)?.Content[SummaryPrefix.Length..] ?? string.Empty;
        var conversation = messages.Where(message => !IsSummaryMessage(message)).ToList();
        var splitIndex = conversation.Count;
        var recentTokens = 0;
        while (splitIndex > 0)
        {
            var cost = ConversationMemoryStore.EstimateTokens(conversation[splitIndex - 1]);
            if (recentTokens + cost > RecentContextTargetTokens && recentTokens > 0) break;
            recentTokens += cost;
            splitIndex--;
        }

        // Never start the retained transcript with an orphaned assistant reply.
        if (splitIndex < conversation.Count && conversation[splitIndex].Role == "assistant") splitIndex++;

        return new MemoryCompactionPlan(
            existingSummary,
            conversation.Take(splitIndex).ToArray(),
            conversation.Skip(splitIndex).ToArray());
    }

    private static bool IsSummaryMessage(ChatMessage message) =>
        message.Role == "system" && message.Content.StartsWith(SummaryPrefix, StringComparison.Ordinal);
}

public sealed record MemoryCompactionPlan(
    string ExistingSummary,
    IReadOnlyList<ChatMessage> MessagesToSummarize,
    IReadOnlyList<ChatMessage> RecentMessages);
