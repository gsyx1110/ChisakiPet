using System.Globalization;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using ChisakiPet.App.Infrastructure;
using ChisakiPet.App.Models;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;

namespace ChisakiPet.App;

public partial class PetSettingsWindow : Window
{
    private readonly AppSettings _initialSettings;
    private readonly Func<AppSettings, string?, string?, Task> _apply;
    private readonly Func<Task> _clearMemory;
    private string? _customPetPath;
    private bool _hasDeepSeekApiKey;

    public PetSettingsWindow(AppSettings settings, bool hasDeepSeekApiKey,
        Func<AppSettings, string?, string?, Task> apply, Func<Task> clearMemory)
    {
        _initialSettings = settings;
        _apply = apply;
        _clearMemory = clearMemory;
        _hasDeepSeekApiKey = hasDeepSeekApiKey;
        InitializeComponent();
        SelectScale(settings.Scale);
        SelectLanguage(settings.UiLanguage);
        AutomaticWalkingBox.IsChecked = settings.AutomaticWalking;
        AlwaysOnTopBox.IsChecked = settings.AlwaysOnTop;
        StartupBox.IsChecked = settings.StartWithWindows;
        PausedBox.IsChecked = settings.Paused;
        LowPowerModeBox.IsChecked = settings.LowPowerMode;
        PersonalityBox.Text = settings.Personality;
        RememberConversationsBox.IsChecked = settings.RememberConversations;
        DeepSeekKeyStatus.Text = hasDeepSeekApiKey ? "A DeepSeek API key is already saved." : "No DeepSeek API key is saved.";
    }

    private void SelectLanguage(string language)
    {
        LanguageBox.SelectedItem = LanguageBox.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag?.ToString(), language, StringComparison.OrdinalIgnoreCase))
            ?? LanguageBox.Items[0];
        ApplyLanguage(language);
    }

    private string CurrentLanguage => ((ComboBoxItem)LanguageBox.SelectedItem).Tag.ToString()!;

    private void OnLanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LanguageBox.SelectedItem is ComboBoxItem)
        {
            ApplyLanguage(CurrentLanguage);
        }
    }

    private void ApplyLanguage(string language)
    {
        Title = PetLocalization.Text(language, "Pet settings", "宠物设置");
        HeaderText.Text = PetLocalization.PetTitle(_initialSettings.PetName, language);
        DescriptionText.Text = PetLocalization.Text(language,
            "Choose how your desktop companion behaves and looks.", "设置桌面宠物的行为与外观。");
        SizeLabel.Text = PetLocalization.Text(language, "Pet size", "宠物大小");
        LanguageLabel.Text = PetLocalization.Text(language, "Language", "界面语言");
        AutomaticWalkingBox.Content = PetLocalization.Text(language, "Enable automatic walking", "启用自动行走");
        AlwaysOnTopBox.Content = PetLocalization.Text(language, "Keep pet above other windows", "始终显示在其他窗口上方");
        StartupBox.Content = PetLocalization.Text(language,
            $"Start {_initialSettings.PetName} with Windows", $"开机时启动{_initialSettings.PetName}");
        PausedBox.Content = PetLocalization.Text(language, "Pause animations and movement", "暂停动画和移动");
        LowPowerModeBox.Content = PetLocalization.Text(language, "Low power mode", "低功耗模式");
        CustomPetHeader.Text = PetLocalization.Text(language, "Custom pet", "自定义宠物");
        AiHeader.Text = PetLocalization.Text(language, "AI chat", "AI 聊天");
        PersonalityLabel.Text = PetLocalization.Text(language, "Personality", "性格");
        AiDescription.Text = PetLocalization.Text(language,
            $"Connect {_initialSettings.PetName} to the configured AI service. Your API key is encrypted for this Windows user.",
            $"为{_initialSettings.PetName}接入已配置的 AI 服务。API Key 会为当前 Windows 用户加密保存。");
        MemoryDescription.Text = PetLocalization.Text(language,
            "Role: companion · persistent 500K long-term context. Older conversations are summarized automatically and survive app restarts.",
            "角色：伴侣 · 持久化 500K 长上下文。超过容量后会自动总结较早对话，退出或重启应用后仍会保留。");
        RememberConversationsBox.Content = PetLocalization.Text(language,
            "Automatically save long-term memory", "自动保存长期记忆");
        ClearMemoryButton.Content = PetLocalization.Text(language,
            "Clear conversation memory", "清空对话记忆");
        OpenMemoryFolderButton.Content = PetLocalization.Text(language,
            "Open memory folder", "打开记忆文件夹");
        if (string.IsNullOrEmpty(DeepSeekKeyBox.Password))
        {
            DeepSeekKeyStatus.Text = PetLocalization.Text(language,
                _hasDeepSeekApiKey ? "A DeepSeek API key is already saved." : "No DeepSeek API key is saved.",
                _hasDeepSeekApiKey ? "已保存 DeepSeek API Key。" : "尚未保存 DeepSeek API Key。");
        }
        CustomPetDescription.Text = PetLocalization.Text(language,
            "Choose a 1536 × 1872 WebP or PNG animation atlas. It will replace the current pet immediately.",
            "选择 1536 × 1872 的 WebP 或 PNG 动画图集，应用后会立即替换当前宠物。");
        ChooseImageButton.Content = PetLocalization.Text(language, "Choose image…", "选择图像…");
        CloseButton.Content = PetLocalization.Text(language, "Close", "关闭");
        ApplyButton.Content = PetLocalization.Text(language, "Apply", "应用");
        if (_customPetPath is null)
        {
            SelectedPetText.Text = PetLocalization.Text(language, "No custom image selected", "尚未选择自定义图像");
        }
    }

    private void SelectScale(double scale)
    {
        foreach (var item in ScaleBox.Items.OfType<ComboBoxItem>())
        {
            if (double.TryParse(item.Tag?.ToString(), CultureInfo.InvariantCulture, out var value) &&
                Math.Abs(value - scale) < .01)
            {
                ScaleBox.SelectedItem = item;
                return;
            }
        }

        ScaleBox.SelectedIndex = 1;
    }

    private void OnChooseImage(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = PetLocalization.Text(CurrentLanguage, "Choose a custom pet animation atlas", "选择自定义宠物动画图集"),
            Filter = PetLocalization.Text(CurrentLanguage,
                "Pet animation atlas (*.webp;*.png)|*.webp;*.png|All files (*.*)|*.*",
                "宠物动画图集 (*.webp;*.png)|*.webp;*.png|所有文件 (*.*)|*.*"),
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        _customPetPath = dialog.FileName;
        SelectedPetText.Text = Path.GetFileName(_customPetPath);
        StatusText.Text = PetLocalization.Text(CurrentLanguage,
            "The selected image will be validated when you apply these settings.", "应用设置时将验证所选图像。");
        StatusText.Foreground = System.Windows.Media.Brushes.DimGray;
    }

    private async void OnClearMemory(object sender, RoutedEventArgs e)
    {
        var result = System.Windows.MessageBox.Show(this,
            PetLocalization.Text(CurrentLanguage,
                $"Clear all of {_initialSettings.PetName}'s saved conversation memory? This cannot be undone.",
                $"要清空{_initialSettings.PetName}全部已保存的对话记忆吗？此操作无法撤销。"),
            PetLocalization.Text(CurrentLanguage, "Clear memory", "清空记忆"),
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        ClearMemoryButton.IsEnabled = false;
        try
        {
            await _clearMemory();
            StatusText.Text = PetLocalization.Text(CurrentLanguage,
                "Conversation memory cleared.", "对话记忆已清空。");
            StatusText.Foreground = System.Windows.Media.Brushes.ForestGreen;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = PetLocalization.Text(CurrentLanguage,
                $"Could not clear memory: {exception.Message}", $"无法清空记忆：{exception.Message}");
            StatusText.Foreground = System.Windows.Media.Brushes.Firebrick;
        }
        finally
        {
            ClearMemoryButton.IsEnabled = true;
        }
    }

    private void OnOpenMemoryFolder(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(AppPaths.SettingsDirectory);
        Process.Start(new ProcessStartInfo("explorer.exe", AppPaths.SettingsDirectory)
        {
            UseShellExecute = true
        });
    }

    private async void OnApply(object sender, RoutedEventArgs e)
    {
        ApplyButton.IsEnabled = false;
        StatusText.Text = PetLocalization.Text(CurrentLanguage, "Applying settings…", "正在应用设置…");
        StatusText.Foreground = System.Windows.Media.Brushes.DimGray;
        try
        {
            await _apply(CreateSettings(), _customPetPath, DeepSeekKeyBox.Password);
            _customPetPath = null;
            if (!string.IsNullOrWhiteSpace(DeepSeekKeyBox.Password))
            {
                DeepSeekKeyBox.Clear();
                _hasDeepSeekApiKey = true;
                DeepSeekKeyStatus.Text = PetLocalization.Text(CurrentLanguage,
                    "DeepSeek API key saved.", "DeepSeek API Key 已保存。");
            }
            SelectedPetText.Text = PetLocalization.Text(CurrentLanguage, "No custom image selected", "尚未选择自定义图像");
            StatusText.Text = PetLocalization.Text(CurrentLanguage, "Settings applied.", "设置已应用。");
            StatusText.Foreground = System.Windows.Media.Brushes.ForestGreen;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            StatusText.Text = PetLocalization.Text(CurrentLanguage,
                $"Could not apply the custom pet: {exception.Message}", $"无法应用自定义宠物：{exception.Message}");
            StatusText.Foreground = System.Windows.Media.Brushes.Firebrick;
        }
        finally
        {
            ApplyButton.IsEnabled = true;
        }
    }

    private AppSettings CreateSettings()
    {
        var selected = (ComboBoxItem)ScaleBox.SelectedItem;
        var scale = double.Parse(selected.Tag.ToString()!, CultureInfo.InvariantCulture);
        return _initialSettings with
        {
            Scale = scale,
            AutomaticWalking = AutomaticWalkingBox.IsChecked == true,
            AlwaysOnTop = AlwaysOnTopBox.IsChecked == true,
            StartWithWindows = StartupBox.IsChecked == true,
            Paused = PausedBox.IsChecked == true,
            UiLanguage = CurrentLanguage
            ,Personality = string.IsNullOrWhiteSpace(PersonalityBox.Text) ? _initialSettings.Personality : PersonalityBox.Text.Trim(),
            RememberConversations = RememberConversationsBox.IsChecked == true
            ,LowPowerMode = LowPowerModeBox.IsChecked == true
        };
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
