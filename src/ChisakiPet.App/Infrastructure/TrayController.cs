using System.Drawing;
using System.Windows.Forms;

namespace ChisakiPet.App.Infrastructure;

public sealed class TrayController : IDisposable
{
    private readonly NotifyIcon _icon;

    public TrayController(Action<PetCommand> execute, Func<PetCommand, bool>? isChecked = null)
    {
        var menu = new ContextMenuStrip();
        var sizeMenu = new ToolStripMenuItem("Size");
        foreach (var command in PetCommandCatalog.Commands)
        {
            var item = new ToolStripMenuItem(GetLabel(command)) { Tag = command };
            item.Click += (_, _) => execute((PetCommand)item.Tag);
            if (IsSize(command)) sizeMenu.DropDownItems.Add(item); else menu.Items.Add(item);
        }
        menu.Items.Insert(3, sizeMenu);
        menu.Opening += (_, _) =>
        {
            if (isChecked is null) return;
            foreach (var item in menu.Items.OfType<ToolStripMenuItem>()
                         .SelectMany(item => item == sizeMenu ? item.DropDownItems.OfType<ToolStripMenuItem>() : [item]))
            {
                if (item.Tag is not PetCommand command) continue;
                item.Checked = isChecked(command);
                item.CheckOnClick = command is PetCommand.AutomaticWalking or PetCommand.AlwaysOnTop or PetCommand.Startup || IsSize(command);
                if (command == PetCommand.PauseResume) item.Text = item.Checked ? "Resume" : "Pause";
                if (command == PetCommand.HideWake) item.Text = item.Checked ? "Wake" : "Hide";
            }
        };
        _icon = new NotifyIcon
        {
            Text = "Chisaki Pet", Visible = true, ContextMenuStrip = menu,
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? throw new InvalidOperationException("Executable path unavailable."))
        };
        _icon.DoubleClick += (_, _) => execute(PetCommand.HideWake);
    }

    public static string GetLabel(PetCommand command) => command switch
    {
        PetCommand.Interact => "Interact with Chisaki", PetCommand.AutomaticWalking => "Automatic walking",
        PetCommand.AlwaysOnTop => "Always on top", PetCommand.Size75 => "Size: 75%",
        PetCommand.Size100 => "Size: 100%", PetCommand.Size125 => "Size: 125%", PetCommand.Size150 => "Size: 150%",
        PetCommand.Startup => "Start with Windows", PetCommand.PauseResume => "Pause / Resume",
        PetCommand.HideWake => "Hide / Wake", PetCommand.ImportFromCodex => "Import from Codex Hatch Pet", PetCommand.Exit => "Exit Chisaki",
        _ => throw new ArgumentOutOfRangeException(nameof(command))
    };

    public static bool IsSize(PetCommand command) => command is
        PetCommand.Size75 or PetCommand.Size100 or PetCommand.Size125 or PetCommand.Size150;

    public void Dispose() { _icon.Visible = false; _icon.ContextMenuStrip?.Dispose(); _icon.Dispose(); }
}
