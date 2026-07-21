namespace ChisakiPet.App.Infrastructure;

public static class PetLocalization
{
    public static bool IsChinese(string? language) => language?.StartsWith("zh", StringComparison.OrdinalIgnoreCase) == true;

    public static string Text(string? language, string english, string chinese) =>
        IsChinese(language) ? chinese : english;

    public static string PetTitle(string? petName, string? language)
    {
        var name = string.IsNullOrWhiteSpace(petName) ? Text(language, "Pet", "宠物") : petName;
        return IsChinese(language) ? name : $"{name} Pet";
    }

    public static string Command(PetCommand command, string? language, string? petName = null)
    {
        var name = string.IsNullOrWhiteSpace(petName) ? Text(language, "Pet", "宠物") : petName;
        return command switch
        {
        PetCommand.Interact => Text(language, $"Interact with {name}", $"与{name}互动"),
        PetCommand.WalkLeft => Text(language, "Walk left", "向左行走"),
        PetCommand.WalkRight => Text(language, "Walk right", "向右行走"),
        PetCommand.Chat => Text(language, $"Chat with {name}", $"与{name}聊天"),
        PetCommand.PetSettings => Text(language, "Pet settings", "宠物设置"),
        PetCommand.AutomaticWalking => Text(language, "Automatic walking", "自动行走"),
        PetCommand.AlwaysOnTop => Text(language, "Always on top", "始终置顶"),
        PetCommand.Size75 => Text(language, "Size: 75%", "大小：75%"),
        PetCommand.Size100 => Text(language, "Size: 100%", "大小：100%"),
        PetCommand.Size125 => Text(language, "Size: 125%", "大小：125%"),
        PetCommand.Size150 => Text(language, "Size: 150%", "大小：150%"),
        PetCommand.Startup => Text(language, $"Start {name} with Windows", $"开机时启动{name}"),
        PetCommand.PauseResume => Text(language, "Pause", "暂停"),
        PetCommand.ActivityQuiet => Text(language, "Activity: Quiet", "活跃度：安静"),
        PetCommand.ActivityNormal => Text(language, "Activity: Normal", "活跃度：正常"),
        PetCommand.ActivityLively => Text(language, "Activity: Lively", "活跃度：活跃"),
        PetCommand.ActivityWorkCompanion => Text(language, "Activity: Work companion", "活跃度：工作陪伴"),
        PetCommand.HideWake => Text(language, "Hide", "隐藏"),
        PetCommand.ImportFromCodex => Text(language, "Import from Codex Hatch Pet", "从 Codex Hatch Pet 导入"),
        PetCommand.Exit => Text(language, $"Exit {name}", $"退出{name}"),
        _ => throw new ArgumentOutOfRangeException(nameof(command))
        };
    }
}
