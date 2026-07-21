using System.Drawing;
using System.Windows.Forms;

namespace ChisakiPet.App.Infrastructure;

public sealed class TrayController : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly Func<string> _language;
    private readonly Func<string> _petName;

    public TrayController(Action<PetCommand> execute, Func<PetCommand, bool>? isChecked = null,
        Func<string>? language = null, Func<string>? petName = null)
    {
        _language = language ?? (() => "en-US");
        _petName = petName ?? (() => "Pet");
        var menu = new ContextMenuStrip();
        var sizeMenu = new ToolStripMenuItem(PetLocalization.Text(_language(), "Size", "大小"));
        foreach (var command in PetCommandCatalog.Commands)
        {
            var item = new ToolStripMenuItem(GetLabel(command, _language(), _petName())) { Tag = command };
            item.Click += (_, _) => execute((PetCommand)item.Tag);
            if (IsSize(command)) sizeMenu.DropDownItems.Add(item); else menu.Items.Add(item);
        }
        menu.Items.Insert(3, sizeMenu);
        _icon = new NotifyIcon
        {
            Text = PetLocalization.PetTitle(_petName(), _language()), Visible = true, ContextMenuStrip = menu,
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? throw new InvalidOperationException("Executable path unavailable."))
        };
        menu.Opening += (_, _) =>
        {
            sizeMenu.Text = PetLocalization.Text(_language(), "Size", "大小");
            _icon.Text = PetLocalization.PetTitle(_petName(), _language());
            foreach (var item in menu.Items.OfType<ToolStripMenuItem>()
                         .SelectMany(item => item == sizeMenu ? item.DropDownItems.OfType<ToolStripMenuItem>() : [item]))
            {
                if (item.Tag is not PetCommand command) continue;
                item.Text = command switch
                {
                    PetCommand.PauseResume when isChecked?.Invoke(command) == true => PetLocalization.Text(_language(), "Resume", "继续"),
                    PetCommand.HideWake when isChecked?.Invoke(command) == true => PetLocalization.Text(_language(), "Wake", "唤醒"),
                    _ => GetLabel(command, _language(), _petName())
                };
                if (isChecked is null) continue;
                item.Checked = isChecked(command);
                item.CheckOnClick = command is PetCommand.AutomaticWalking or PetCommand.AlwaysOnTop or PetCommand.Startup || IsSize(command) || IsActivity(command);
            }
        };
        _icon.DoubleClick += (_, _) => execute(PetCommand.HideWake);
    }

    public static string GetLabel(PetCommand command, string? language = null, string? petName = null) =>
        PetLocalization.Command(command, language, petName);

    public static bool IsSize(PetCommand command) => command is
        PetCommand.Size75 or PetCommand.Size100 or PetCommand.Size125 or PetCommand.Size150;

    public static bool IsActivity(PetCommand command) => command is
        PetCommand.ActivityQuiet or PetCommand.ActivityNormal or PetCommand.ActivityLively or PetCommand.ActivityWorkCompanion;

    public void Dispose() { _icon.Visible = false; _icon.ContextMenuStrip?.Dispose(); _icon.Dispose(); }
}
