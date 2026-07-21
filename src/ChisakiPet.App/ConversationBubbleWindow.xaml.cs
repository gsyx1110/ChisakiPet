using System.Net.Http;
using System.IO;
using System.Windows;
using System.Windows.Input;
using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Models;

namespace ChisakiPet.App;

public partial class ConversationBubbleWindow : Window
{
    private const double ScreenMargin = 12;
    private readonly DeepSeekChatClient _client;
    private readonly ConversationMemoryStore _memoryStore;
    private readonly ConversationMemoryCompactor _memoryCompactor;
    private readonly string _language;
    private readonly string _petName;
    private readonly string _personality;
    private readonly bool _rememberConversations;
    private readonly List<ChatMessage> _conversation = [];
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Task<IReadOnlyList<ChatMessage>> _loadMemoryTask;
    private bool _memoryLoaded;

    public ConversationBubbleWindow(DeepSeekChatClient client, ConversationMemoryStore memoryStore,
        ConversationMemoryCompactor memoryCompactor,
        string language, string petName, string personality, bool rememberConversations)
    {
        _client = client;
        _memoryStore = memoryStore;
        _memoryCompactor = memoryCompactor;
        _language = language;
        _petName = petName;
        _personality = personality;
        _rememberConversations = rememberConversations;
        _loadMemoryTask = rememberConversations
            ? memoryStore.LoadAsync(_lifetime.Token)
            : Task.FromResult<IReadOnlyList<ChatMessage>>([]);
        InitializeComponent();
        HeaderText.Text = PetLocalization.Text(language, $"{petName}'s cloud", $"{petName}的云朵");
        ReplyText.Text = PetLocalization.Text(language,
            $"Hi, I am {petName}. What would you like to talk about?",
            $"你好呀，我是{petName}。想和我聊点什么？");
        InputBox.ToolTip = PetLocalization.Text(language, $"Ask {petName}", $"问问{petName}");
        SendButton.Content = PetLocalization.Text(language, "Send", "发送");
        Loaded += OnLoaded;
        Closed += (_, _) => _lifetime.Cancel();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await EnsureMemoryLoadedAsync();
            ShowLatestRememberedExchange();
            StatusText.Text = _conversation.Count == 0
                ? PetLocalization.Text(_language, "Long-term memory is empty · 500K context",
                    "长期记忆为空 · 500K 上下文")
                : PetLocalization.Text(_language, "Long-term memory restored · 500K context",
                    "已恢复长期记忆 · 500K 上下文");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            StatusText.Text = PetLocalization.Text(_language,
                $"Could not load long-term memory: {exception.Message}",
                $"无法读取长期记忆：{exception.Message}");
        }
        finally
        {
            InputBox.Focus();
        }
    }

    public void PositionNear(double petLeft, double petTop, double petWidth)
    {
        var workArea = SystemParameters.WorkArea;
        var desiredLeft = petLeft + petWidth - 28;
        var desiredTop = petTop - Height + 86;
        Left = Math.Clamp(desiredLeft, workArea.Left + ScreenMargin, workArea.Right - Width - ScreenMargin);
        Top = Math.Clamp(desiredTop, workArea.Top + ScreenMargin, workArea.Bottom - Height - ScreenMargin);
    }

    private void OnInputKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OnSend(sender, e);
            e.Handled = true;
        }
    }

    private async void OnSend(object sender, RoutedEventArgs e)
    {
        var text = InputBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(text)) return;

        SendButton.IsEnabled = false;
        try
        {
            await EnsureMemoryLoadedAsync();
            InputBox.Clear();
            QuestionText.Text = PetLocalization.Text(_language, $"You: {text}", $"你：{text}");
            QuestionPanel.Visibility = Visibility.Visible;
            _conversation.Add(new ChatMessage("user", text));
            await CompactMemoryIfNeededAsync();
            if (_rememberConversations)
                await _memoryStore.SaveAsync(MemoryPrivacyFilter.Sanitize(_conversation), _lifetime.Token);
            ReplyText.Text = PetLocalization.Text(_language, "Let me think…", "让我想想…");
            StatusText.Text = PetLocalization.Text(_language,
                $"{_petName} is replying…", $"{_petName}正在回复…");
            var answer = await _client.CompleteAsync(_conversation, _petName, _personality, _lifetime.Token);
            _conversation.Add(new ChatMessage("assistant", answer));
            await CompactMemoryIfNeededAsync();
            if (_rememberConversations)
                await _memoryStore.SaveAsync(MemoryPrivacyFilter.Sanitize(_conversation), _lifetime.Token);
            ReplyText.Text = answer;
            StatusText.Text = string.Empty;
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException or
                                          IOException or UnauthorizedAccessException or InvalidDataException)
        {
            ReplyText.Text = PetLocalization.Text(_language,
                "I could not reply just now.",
                "我刚才没能回复成功。 ");
            StatusText.Text = exception.Message;
        }
        finally
        {
            SendButton.IsEnabled = true;
            InputBox.Focus();
        }
    }

    private async Task EnsureMemoryLoadedAsync()
    {
        if (_memoryLoaded) return;
        var saved = await _loadMemoryTask;
        _conversation.Clear();
        _conversation.AddRange(saved);
        _memoryLoaded = true;
    }

    private async Task CompactMemoryIfNeededAsync()
    {
        if (!_memoryCompactor.NeedsCompaction(_conversation)) return;
        StatusText.Text = PetLocalization.Text(_language,
            "Compressing older memories…", "正在压缩较早的记忆…");
        await _memoryCompactor.CompactIfNeededAsync(_conversation, _petName, _lifetime.Token);
    }

    private void ShowLatestRememberedExchange()
    {
        var latestAnswer = _conversation.LastOrDefault(message => message.Role == "assistant");
        var latestQuestion = _conversation.LastOrDefault(message => message.Role == "user");
        if (latestAnswer is not null) ReplyText.Text = latestAnswer.Content;
        if (latestQuestion is not null)
        {
            QuestionText.Text = PetLocalization.Text(_language,
                $"You: {latestQuestion.Content}", $"你：{latestQuestion.Content}");
            QuestionPanel.Visibility = Visibility.Visible;
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
