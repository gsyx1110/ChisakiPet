using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Models;

namespace ChisakiPet.Tests.Infrastructure;

public sealed class ConversationMemoryStoreTests
{
    [Fact]
    public async Task SaveLoadAndClearSurviveStoreRecreation()
    {
        var directory = Path.Combine(Path.GetTempPath(), "ChisakiPetMemoryTests", Guid.NewGuid().ToString("N"));
        var messages = new[]
        {
            new ChatMessage("user", "记住我喜欢夏天"),
            new ChatMessage("assistant", "我会记住的")
        };

        try
        {
            await new ConversationMemoryStore(directory).SaveAsync(messages);
            var restored = await new ConversationMemoryStore(directory).LoadAsync();
            Assert.Equal(messages, restored);

            await new ConversationMemoryStore(directory).ClearAsync();
            Assert.Empty(await new ConversationMemoryStore(directory).LoadAsync());
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory);
        }
    }

    [Fact]
    public void TrimKeepsNewestCompleteConversationWithinBudget()
    {
        var messages = new[]
        {
            new ChatMessage("user", "old question"),
            new ChatMessage("assistant", "old answer"),
            new ChatMessage("user", "new question"),
            new ChatMessage("assistant", "new answer")
        };

        var budget = ConversationMemoryStore.EstimateTokens(messages[2]) +
                     ConversationMemoryStore.EstimateTokens(messages[3]);
        var retained = ConversationMemoryStore.TrimToTokenBudget(messages, budget);

        Assert.Equal(messages[2..], retained);
    }

    [Fact]
    public void ChineseCharactersCountAsIndividualTokensForSafeEstimation()
    {
        Assert.Equal(8, ConversationMemoryStore.EstimateTokens(new ChatMessage("user", "小宠你好")));
    }

    [Fact]
    public void CompactionPlanSummarizesOldPairsAndKeepsRecentPairsVerbatim()
    {
        var largeText = new string('a', 400_000);
        var messages = Enumerable.Range(0, 6)
            .Select(index => new ChatMessage(index % 2 == 0 ? "user" : "assistant", largeText + index))
            .ToArray();

        var plan = ConversationMemoryCompactor.CreatePlan(messages);

        Assert.NotNull(plan);
        Assert.Equal(messages[..4], plan.MessagesToSummarize);
        Assert.Equal(messages[4..], plan.RecentMessages);
        Assert.Equal("user", plan.RecentMessages[0].Role);
    }
}
