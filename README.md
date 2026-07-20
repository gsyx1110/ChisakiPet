# Chisaki Pet

Chisaki Pet is a small, silent Windows desktop companion. It plays no audio, runs locally, does not require a network connection, and does not send telemetry.

## Install and run

### Installer

Run `ChisakiPet-Setup-<version>.exe`. The per-user installer writes the application to `%LocalAppData%\Programs\ChisakiPet`, creates a Start menu shortcut, and can optionally create a desktop shortcut. Administrator rights are not required.

Windows startup is off by default and installation does not enable it. You can enable or disable **Start with Windows** later from the pet or tray menu.

### Portable

Place the contents of `artifacts\portable` in a writable location and run `ChisakiPet.App.exe`. The portable build is self-contained, so a separate .NET installation is not required.

Only one copy runs at a time. Starting the executable again activates the existing copy and the second process exits.

## Controls

- Click the pet to interact with it; double-click for its alternate interaction.
- Drag the pet with the left mouse button to reposition it.
- Right-click the pet to open commands for interaction, automatic walking, size, always-on-top, startup, pause, hide, and exit.
- Use the notification-area icon for the same commands. Double-click the tray icon to hide or wake the pet.
- Choose **Import from Codex Hatch Pet** from either menu to locate the standard Codex atlas, validate it, copy it into the app data directory, and apply it immediately. The default source is `%USERPROFILE%\Documents\Playground\hatch-pet-chisaki\final\spritesheet.webp`.

Settings are saved under `%LocalAppData%\ChisakiPet`. They include position, monitor, size, automatic walking, always-on-top, startup, and paused state.

## Uninstall

Uninstall from Windows **Installed apps** or the application's uninstaller. The uninstall process always removes the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\ChisakiPet` startup entry. Settings are kept by default; select the unchecked **Remove Chisaki settings** option in the uninstall window to delete `%LocalAppData%\ChisakiPet` as well.

For managed deployment, use `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` with the installer. The Inno Setup uninstaller accepts the same switches; silent uninstall keeps settings because removal is off by default.

## Build a release

Prerequisites:

- Windows 10 or later
- .NET 8 SDK
- Inno Setup 6
- PowerShell 5.1 or later

The repository's `NuGet.config` uses the checked-out `.local-nuget` feed. Restore and release creation are offline and must not replace that config with an internet package source.

From the repository root:

```powershell
.\packaging\publish.ps1
```

The script cleans `artifacts`, restores, builds, runs all tests, publishes a self-contained single-file `win-x64` portable executable, and compiles the installer. Paths and version can be overridden explicitly:

Successful builds create `artifacts\portable\ChisakiPet.App.exe` and `artifacts\installer\ChisakiPet-Setup-<version>.exe`.

```powershell
.\packaging\publish.ps1 `
  -DotnetPath 'C:\Users\93491\.dotnet8\dotnet.exe' `
  -InnoSetupPath 'C:\Users\93491\AppData\Local\Programs\Inno Setup 6\ISCC.exe' `
  -Version '1.0.0'
```

Use `-DryRun` to validate required files, tools, parameters, and the commands that would run without deleting or creating artifacts:

```powershell
.\packaging\publish.ps1 -DryRun
```

The build is silent except for SDK, test, and compiler progress. The application itself has no network dependency and can run offline.
