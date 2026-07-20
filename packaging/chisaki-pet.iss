#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

#define AppName "Chisaki Pet"
#define AppPublisher "Chisaki Pet"
#define AppExeName "ChisakiPet.App.exe"

[Setup]
AppId={{A669FC26-E020-49C9-B10C-26F5C25216D3}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\ChisakiPet
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\artifacts\installer
OutputBaseFilename=ChisakiPet-Setup-{#AppVersion}
SetupIconFile=..\src\ChisakiPet.App\Assets\chisaki.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "..\artifacts\portable\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "ChisakiPet"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent

[Code]
var
  RemoveSettings: Boolean;

function ConfirmUninstallOptions(): Boolean;
var
  OptionsForm: TSetupForm;
  PromptLabel: TNewStaticText;
  RemoveSettingsCheckBox: TNewCheckBox;
  ContinueButton: TNewButton;
  CancelButton: TNewButton;
begin
  OptionsForm := CreateCustomForm(ScaleX(420), ScaleY(150), False, True);
  try
    OptionsForm.Caption := 'Uninstall Chisaki Pet';
    OptionsForm.Position := poScreenCenter;

    PromptLabel := TNewStaticText.Create(OptionsForm);
    PromptLabel.Parent := OptionsForm;
    PromptLabel.Left := ScaleX(16);
    PromptLabel.Top := ScaleY(16);
    PromptLabel.Width := OptionsForm.ClientWidth - ScaleX(32);
    PromptLabel.Caption := 'Choose whether to remove your local Chisaki Pet settings.';

    RemoveSettingsCheckBox := TNewCheckBox.Create(OptionsForm);
    RemoveSettingsCheckBox.Parent := OptionsForm;
    RemoveSettingsCheckBox.Left := ScaleX(16);
    RemoveSettingsCheckBox.Top := ScaleY(52);
    RemoveSettingsCheckBox.Width := OptionsForm.ClientWidth - ScaleX(32);
    RemoveSettingsCheckBox.Caption := 'Remove Chisaki settings';
    RemoveSettingsCheckBox.Checked := False;

    ContinueButton := TNewButton.Create(OptionsForm);
    ContinueButton.Parent := OptionsForm;
    ContinueButton.Caption := 'Continue';
    ContinueButton.ModalResult := mrOk;
    ContinueButton.Default := True;
    ContinueButton.Left := OptionsForm.ClientWidth - ScaleX(184);
    ContinueButton.Top := OptionsForm.ClientHeight - ScaleY(40);
    ContinueButton.Width := ScaleX(80);

    CancelButton := TNewButton.Create(OptionsForm);
    CancelButton.Parent := OptionsForm;
    CancelButton.Caption := 'Cancel';
    CancelButton.ModalResult := mrCancel;
    CancelButton.Cancel := True;
    CancelButton.Left := OptionsForm.ClientWidth - ScaleX(96);
    CancelButton.Top := ContinueButton.Top;
    CancelButton.Width := ScaleX(80);

    Result := OptionsForm.ShowModal = mrOk;
    if Result then
      RemoveSettings := RemoveSettingsCheckBox.Checked;
  finally
    OptionsForm.Free();
  end;
end;

function InitializeUninstall(): Boolean;
begin
  RemoveSettings := False;
  if UninstallSilent then
    Result := True
  else
    Result := ConfirmUninstallOptions();
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall) and RemoveSettings then
  begin
    DelTree(ExpandConstant('{localappdata}\ChisakiPet'), True, True, True);
  end;
end;
