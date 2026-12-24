#ifndef Channel
  #define Channel "Production"
#endif
#ifndef MyAppVersion
  #define MyAppVersion "0.0.0"
#endif

#if Channel == "Test"
  #define MyAppName "Kanban Task Board (Test)"
  #define MyAppId "18423CD5-03AE-4CED-8914-EFD56BF5CF28"
  #define DataFolderName "KanbanApp.Test"
  #define RunValueSuffix "-Test"
  #define LinkScheme "kanbantask-test"
  #define FileExt ".kanbantask-test"
  #define FileProgId "KanbanTaskBoard.Task.Test"
  #define ExportExt ".kanbanexport-test"
  #define ExportProgId "KanbanTaskBoard.Export.Test"
  #define AddInProgId "KanbanTaskBoard.OutlookAddIn.Test"
  #define AddInClsid "fc90a372-1410-428c-b460-df6dca442d91"
  #define AddInAssembly "KanbanOutlookAddIn.Test"
  #define AddInLabel "Add to Kanban (Test)"
#else
  #define MyAppName "Kanban Task Board"
  #define MyAppId "4172C30A-F96E-4741-B3A1-B16770195903"
  #define DataFolderName "KanbanApp"
  #define RunValueSuffix ""
  #define LinkScheme "kanbantask"
  #define FileExt ".kanbantask"
  #define FileProgId "KanbanTaskBoard.Task"
  #define ExportExt ".kanbanexport"
  #define ExportProgId "KanbanTaskBoard.Export"
  #define AddInProgId "KanbanTaskBoard.OutlookAddIn"
  #define AddInClsid "d72d3d5a-767f-4a8f-9449-9db338e22662"
  #define AddInAssembly "KanbanOutlookAddIn"
  #define AddInLabel "Add to Kanban"
#endif

#define MyAppPublisher "Jeremy Hillier Consulting Inc"
#define MyAppExeName "KanbanApp.exe"

; The Add to Kanban button for classic Outlook (src\KanbanOutlookAddIn). The class is the same in both builds; the ProgID, CLSID
; and assembly name above tell the two builds apart, and must match src\KanbanOutlookAddIn\Identity.cs. The build script
; passes AddInFolder: the version and a short hash of the signed DLL, so every build lands in a folder of its own.
#define AddInClass "KanbanOutlookAddIn.Connect"
#ifndef AddInFolder
  #define AddInFolder MyAppVersion
#endif

; While the app is in beta, Setup says so in its title bar, on its Welcome and Finished pages and in
; the Windows list of installed apps. Delete this line when the beta ends. MyAppName itself stays
; plain: it names the install folder and is how Setup finds the running app's window.
#define Beta
#ifdef Beta
  #define BetaSuffix " Beta"
#else
  #define BetaSuffix ""
#endif

[Setup]
AppId={{{#MyAppId}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}{#BetaSuffix}
AppPublisher={#MyAppPublisher}
DefaultDirName={userpf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=lowest
; No AppMutex: Setup handles a running copy itself (PrepareToInstall below) - it offers to close the app,
; which refuses while a task is being edited. CloseApplications stays as the fallback for anything else.
CloseApplications=yes
RestartApplications=yes
UninstallDisplayIcon={app}\{#MyAppExeName}
; Signed by installer\build-installers.ps1 when installer\signing.json exists (see installer\Signing.ps1): the
; build defines Signed and the "azuresign" tool, and Inno Setup signs this setup and its uninstaller.
#ifdef Signed
SignTool=azuresign
SignedUninstaller=yes
#endif
OutputDir=Output
OutputBaseFilename={#MyAppName}-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\src\KanbanApp\Assets\app.ico
; The licence agreement the customer accepts before installing. The same file is inside the exe
; (About > Licence Agreement), so there is one text to maintain.
LicenseFile=..\src\KanbanApp\Legal\EULA.txt
WizardImageFile=WizardImage.bmp
WizardSmallImageFile=WizardSmallImage.bmp

#ifdef Beta
[Messages]
SetupWindowTitle=Setup - %1{#BetaSuffix}
WelcomeLabel1=Welcome to the [name]{#BetaSuffix} Setup Wizard
FinishedHeadingLabel=Completing the [name]{#BetaSuffix} Setup Wizard
#endif

; The Add to Kanban button for classic Outlook (the new Outlook cannot load this kind of add-in) is chosen with an ordinary
; check box on Setup's Outlook page, ticked every time Setup runs (OutlookCheck in [Code]); the entries below use
; Check: WantOutlookButton. Not a [Tasks] entry: Inno Setup's task list draws its check box clipped at 150% display scaling,
; and it remembered an unticked box from an earlier run. Running Setup with the box unticked takes the button away
; (CurStepChanged below).

[Files]
Source: "..\publish\{#Channel}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
; In a folder named for this build, so an update never has to close Outlook: Outlook keeps the DLL it has loaded locked, the
; registry simply points at the new folder, and the old one is removed at a later install. The folder name holds a hash of
; the file, so a file already there is this very file and is left alone, locked or not.
Source: "..\publish\{#Channel}\OutlookAddIn\{#AddInAssembly}.dll"; DestDir: "{app}\OutlookAddIn\{#AddInFolder}"; Flags: ignoreversion onlyifdoesntexist uninsrestartdelete; Check: WantOutlookButton
; The release notes, rendered from CHANGELOG.md by render-whats-new.ps1 during the build. Carried
; inside the setup and read by [Code] below; never installed.
Source: "Output\WhatsNew.txt"; Flags: dontcopy

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"

; "Start when Windows starts" (Settings) writes this value; Setup creates nothing here, but uninstalling removes it.
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "KanbanTaskBoard{#RunValueSuffix}"; Flags: uninsdeletevalue dontcreatekey
; Versions before 0.189.0 kept a copy of an Outlook button choice here for the add-in. Nothing writes it now; Setup
; creates nothing here, and uninstalling removes what an older version left.
Root: HKCU; Subkey: "Software\{#MyAppName}"; Flags: uninsdeletekey dontcreatekey

; Links to a task (kanbantask://task/...) put in Outlook events and emails open the app. The app writes the same
; keys each time it starts (Services/TaskLinks), so Setup only gives it a head start; uninstalling removes them.
Root: HKCU; Subkey: "Software\Classes\{#LinkScheme}"; ValueType: string; ValueData: "URL:{#MyAppName}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\{#LinkScheme}"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\{#LinkScheme}\DefaultIcon"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"",0"
Root: HKCU; Subkey: "Software\Classes\{#LinkScheme}\shell\open\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" ""%1"""

; The task file attached to an emailed task (.kanbantask) opens the app and imports it. The app writes the same
; keys each time it starts (Services/TaskFileType); uninstalling removes them.
Root: HKCU; Subkey: "Software\Classes\{#FileExt}"; ValueType: string; ValueData: "{#FileProgId}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\{#FileProgId}"; ValueType: string; ValueData: "{#MyAppName} task"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\{#FileProgId}\DefaultIcon"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"",0"
Root: HKCU; Subkey: "Software\Classes\{#FileProgId}\shell\open\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" ""%1"""
; A task export (.kanbanexport, Export Tasks on the board) opens the app and imports it, the same way.
Root: HKCU; Subkey: "Software\Classes\{#ExportExt}"; ValueType: string; ValueData: "{#ExportProgId}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\{#ExportProgId}"; ValueType: string; ValueData: "{#MyAppName} export"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\{#ExportProgId}\DefaultIcon"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"",0"
Root: HKCU; Subkey: "Software\Classes\{#ExportProgId}\shell\open\command"; ValueType: string; ValueData: """{app}\{#MyAppExeName}"" ""%1"""

; The Outlook add-in, registered for this user only (no administrator rights). A .NET Framework add-in is loaded through
; mscoree.dll, which finds the class by the name and the CodeBase written here. The class keys go in both registry views so
; 32-bit Outlook finds them as well as 64-bit. Every key is removed on uninstall; if Outlook holds the DLL, the file goes at
; the next install or restart, and uninstalling never fails over it.
Root: HKCU64; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}"; ValueType: string; ValueData: "{#AddInLabel}"; Flags: uninsdeletekey; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\ProgId"; ValueType: string; ValueData: "{#AddInProgId}"; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueData: "mscoree.dll"; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "Class"; ValueData: "{#AddInClass}"; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "Assembly"; ValueData: "{#AddInAssembly}, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null"; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "RuntimeVersion"; ValueData: "v4.0.30319"; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "CodeBase"; ValueData: "{code:AddInCodeBase}"; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\{#AddInProgId}"; ValueType: string; ValueData: "{#AddInLabel}"; Flags: uninsdeletekey; Check: WantOutlookButton
Root: HKCU64; Subkey: "Software\Classes\{#AddInProgId}\CLSID"; ValueType: string; ValueData: "{{{#AddInClsid}}"; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}"; ValueType: string; ValueData: "{#AddInLabel}"; Flags: uninsdeletekey; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\ProgId"; ValueType: string; ValueData: "{#AddInProgId}"; Flags:; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueData: "mscoree.dll"; Flags:; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Flags:; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "Class"; ValueData: "{#AddInClass}"; Flags:; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "Assembly"; ValueData: "{#AddInAssembly}, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null"; Flags:; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "RuntimeVersion"; ValueData: "v4.0.30319"; Flags:; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\CLSID\{{{#AddInClsid}}\InprocServer32"; ValueType: string; ValueName: "CodeBase"; ValueData: "{code:AddInCodeBase}"; Flags:; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\{#AddInProgId}"; ValueType: string; ValueData: "{#AddInLabel}"; Flags: uninsdeletekey; Check: WantOutlookButton
Root: HKCU32; Subkey: "Software\Classes\{#AddInProgId}\CLSID"; ValueType: string; ValueData: "{{{#AddInClsid}}"; Flags:; Check: WantOutlookButton
; Outlook's own list of add-ins: LoadBehavior 3 loads it each time Outlook starts. Shared by 32-bit and 64-bit Outlook.
Root: HKCU; Subkey: "Software\Microsoft\Office\Outlook\Addins\{#AddInProgId}"; ValueType: string; ValueName: "FriendlyName"; ValueData: "{#AddInLabel}"; Flags: uninsdeletekey; Check: WantOutlookButton
Root: HKCU; Subkey: "Software\Microsoft\Office\Outlook\Addins\{#AddInProgId}"; ValueType: string; ValueName: "Description"; ValueData: "Starts a new {#MyAppName} task from the selected email. The email is saved on this computer only; nothing is sent anywhere."; Check: WantOutlookButton
Root: HKCU; Subkey: "Software\Microsoft\Office\Outlook\Addins\{#AddInProgId}"; ValueType: dword; ValueName: "LoadBehavior"; ValueData: "3"; Check: WantOutlookButton

; Older add-in folders that Outlook still held when they were replaced, and the whole folder on uninstall.
[UninstallDelete]
Type: filesandordirs; Name: "{app}\OutlookAddIn"

[Run]
Filename: "{app}\{#MyAppExeName}"; Parameters: "--seed-data-folder ""{code:GetDataFolder}"""; Flags: runhidden nowait skipifsilent; StatusMsg: "Setting up data storage..."
; No postinstall entry to start the app, on purpose: Inno Setup draws that choice in its check list control,
; whose check box is clipped at 150% display scaling. The Start box on the Finished page is an ordinary check
; box made in [Code] instead (LaunchCheck). The seed run above exits before the app's single-copy check, so
; it never stops the app from starting.

[Code]
var
  DataDirPage: TInputDirWizardPage;
  LaunchCheck: TNewCheckBox;
  OutlookPage: TWizardPage;
  OutlookCheck: TNewCheckBox;
  PreviousVersion: String;
  IsUpdate: Boolean;

function GetInstalledVersion(): String;
var
  UninstallKey: String;
begin
  Result := '';
  UninstallKey := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#MyAppId}}_is1';
  // Check both hives: a per-user install (the normal case here) registers under HKCU, but fall
  // back to HKLM in case a previous version was ever installed elevated.
  if RegQueryStringValue(HKCU, UninstallKey, 'DisplayVersion', Result) then exit;
  RegQueryStringValue(HKLM, UninstallKey, 'DisplayVersion', Result);
end;

{ "0.127.1" against "0.120.2", part by part: 1 when the first is newer, -1 when older, 0 when
  the same. A part that is not a number counts as 0, so an odd DisplayVersion still compares. }
function CompareVersions(const A, B: String): Integer;
var
  PartA, PartB: Integer;
  RestA, RestB: String;
  DotA, DotB: Integer;
begin
  Result := 0;
  RestA := A;
  RestB := B;
  while (RestA <> '') or (RestB <> '') do
  begin
    DotA := Pos('.', RestA);
    if DotA > 0 then begin PartA := StrToIntDef(Copy(RestA, 1, DotA - 1), 0); Delete(RestA, 1, DotA); end
    else begin PartA := StrToIntDef(RestA, 0); RestA := ''; end;
    DotB := Pos('.', RestB);
    if DotB > 0 then begin PartB := StrToIntDef(Copy(RestB, 1, DotB - 1), 0); Delete(RestB, 1, DotB); end
    else begin PartB := StrToIntDef(RestB, 0); RestB := ''; end;
    if PartA > PartB then begin Result := 1; exit; end;
    if PartA < PartB then begin Result := -1; exit; end;
  end;
end;

{ Every version newer than the one installed, as WhatsNew.txt lays them out: a "#version" marker
  line starts each version, and what follows it is shown as written. The list is newest first, so
  it stops at the first version that is not newer: the 1.0.0-1.2.0 entries at the very end predate
  the move back to 0.x numbering and would otherwise count as newer than everything. Empty when
  there is nothing newer to tell, or the file could not be read. }
function WhatsNewSince(const InstalledVersion: String): String;
var
  Lines: TArrayOfString;
  I: Integer;
begin
  Result := '';
  ExtractTemporaryFile('WhatsNew.txt');
  if not LoadStringsFromFile(ExpandConstant('{tmp}\WhatsNew.txt'), Lines) then exit;
  for I := 0 to GetArrayLength(Lines) - 1 do
  begin
    if Copy(Lines[I], 1, 1) = '#' then
    begin
      if CompareVersions(Copy(Lines[I], 2, Length(Lines[I]) - 1), InstalledVersion) <= 0 then break;
    end
    else
      Result := Result + Lines[I] + #13#10;
  end;
  Result := Trim(Result);
end;

{ The paragraph the Welcome page adds while the app is in beta; empty after it. }
function BetaNotice(): String;
begin
#ifdef Beta
  Result := 'This is a beta: an early version released for testing and feedback, and free while the beta lasts. ' +
            'It may contain errors and may change from one version to the next, so keep a backup of your task data.' + #13#10#13#10;
#else
  Result := '';
#endif
end;

{ The Outlook page: what the button does, and the box, ticked every time Setup runs. An ordinary check box, as the
  Finished page's Start box is, so it lines up at every display scaling. }
procedure CreateOutlookPage;
var
  Info: TNewStaticText;
begin
  OutlookPage := CreateCustomPage(DataDirPage.ID, 'Outlook', 'Add a button to classic Outlook?');

  Info := TNewStaticText.Create(OutlookPage);
  Info.Parent := OutlookPage.Surface;
  Info.Width := OutlookPage.SurfaceWidth;
  Info.WordWrap := True;
  Info.AutoSize := True;
  Info.Caption := 'The Add to Kanban button starts a new {#MyAppName} task from the email selected in Outlook, with the email attached.' + #13#10#13#10 +
                  'It works with classic Outlook only, not the new Outlook. The email is saved on this computer only; nothing is sent anywhere.';

  OutlookCheck := TNewCheckBox.Create(OutlookPage);
  OutlookCheck.Parent := OutlookPage.Surface;
  OutlookCheck.Caption := '&Add an Add to Kanban button to Outlook';
  OutlookCheck.Checked := True;
  OutlookCheck.SetBounds(0, Info.Top + Info.Height + ScaleY(16), OutlookPage.SurfaceWidth, ScaleY(21));
end;

{ Whether to install the Outlook button: the box on the Outlook page (ticked unless unticked in this run, so a silent
  install adds it too). }
function WantOutlookButton(): Boolean;
begin
  Result := (OutlookCheck = nil) or OutlookCheck.Checked;
end;

procedure InitializeWizard;
var
  Notes: String;
begin
  PreviousVersion := GetInstalledVersion();
  IsUpdate := PreviousVersion <> '';

  { What changed between the version on this machine and this one, on its own page after Welcome.
    Only on an update: a first install has nothing to compare against, and the app's own What's New
    screen opens after an update anyway. }
  if IsUpdate then
  begin
    Notes := WhatsNewSince(PreviousVersion);
    if Notes <> '' then
      CreateOutputMsgMemoPage(wpWelcome, 'What''s New',
        'Changes since version ' + PreviousVersion,
        'This update brings {#MyAppName} to version {#MyAppVersion}{#BetaSuffix}. Here is what has changed:',
        Notes);
  end;

  if IsUpdate then
    WizardForm.WelcomeLabel2.Caption :=
      'Setup will update {#MyAppName} from version ' + PreviousVersion + ' to version {#MyAppVersion}{#BetaSuffix}.' + #13#10#13#10 +
      BetaNotice() +
      'It is recommended that you close all other applications before continuing.'
  else
    WizardForm.WelcomeLabel2.Caption :=
      'Setup will install {#MyAppName} version {#MyAppVersion}{#BetaSuffix} on your computer.' + #13#10#13#10 +
      BetaNotice() +
      'It is recommended that you close all other applications before continuing.';

  DataDirPage := CreateInputDirPage(wpSelectDir,
    'Select Task Data Location', 'Where should {#MyAppName} store your task data?',
    'Setup will store your task database, and any screenshots you attach to tasks, in the folder below.' + #13#10 +
    'You can change this later from within the app (Settings > Data Storage).',
    False, '');
  DataDirPage.Add('');
  DataDirPage.Values[0] := ExpandConstant('{localappdata}\{#DataFolderName}');

  CreateOutlookPage;

  LaunchCheck := TNewCheckBox.Create(WizardForm);
  LaunchCheck.Parent := WizardForm.FinishedPage;
  LaunchCheck.Caption := '&Start {#MyAppName}';
  LaunchCheck.Checked := True;
  LaunchCheck.Visible := False;
end;

{ The Start box goes under the finished text, whose height is only known once the page shows. It is
  left out when Setup is asking to restart the computer instead. }
procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID <> wpFinished then exit;
  LaunchCheck.SetBounds(WizardForm.FinishedLabel.Left + ScaleX(2),
    WizardForm.FinishedLabel.Top + WizardForm.FinishedLabel.Height + ScaleY(14),
    WizardForm.FinishedLabel.Width - ScaleX(2), ScaleY(21));
  LaunchCheck.Visible := not WizardForm.YesRadio.Visible;
end;

{ ----- The Outlook add-in ----- }

{ Where Outlook loads the add-in from, as the file URL the .NET loader wants (forward slashes). }
function AddInCodeBase(Param: String): String;
begin
  Result := 'file:///' + ExpandConstant('{app}\OutlookAddIn\{#AddInFolder}\{#AddInAssembly}.dll');
  StringChangeEx(Result, '\', '/', True);
end;

{ Takes the button away: its registration in both registry views and Outlook's list, and its files. A file Outlook has
  loaded cannot be deleted while it runs and is left for a later install; nothing here ever fails Setup. }
procedure RemoveAddIn;
begin
  RegDeleteKeyIncludingSubkeys(HKCU64, 'Software\Classes\CLSID\{{#AddInClsid}}');
  RegDeleteKeyIncludingSubkeys(HKCU32, 'Software\Classes\CLSID\{{#AddInClsid}}');
  RegDeleteKeyIncludingSubkeys(HKCU64, 'Software\Classes\{#AddInProgId}');
  RegDeleteKeyIncludingSubkeys(HKCU32, 'Software\Classes\{#AddInProgId}');
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Microsoft\Office\Outlook\Addins\{#AddInProgId}');
  DelTree(ExpandConstant('{app}\OutlookAddIn'), True, True, True);
end;

{ Every add-in folder but this build's: older ones are no longer needed once the registry points at the new one. }
procedure RemoveOldAddInFolders;
var
  Root: String;
  Find: TFindRec;
begin
  Root := ExpandConstant('{app}\OutlookAddIn\');
  if FindFirst(Root + '*', Find) then
  try
    repeat
      if ((Find.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0) and (Find.Name <> '.') and (Find.Name <> '..')
         and (CompareText(Find.Name, '{#AddInFolder}') <> 0) then
        DelTree(Root + Find.Name, True, True, True);
    until not FindNext(Find);
  finally
    FindClose(Find);
  end;
end;

{ Started once Finish is clicked, as the user who ran Setup, and not waited for. }
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if CurStep = ssInstall then
  begin
    if not WantOutlookButton then RemoveAddIn;
  end;
  if (CurStep = ssPostInstall) and WantOutlookButton then RemoveOldAddInFolders;
  if (CurStep = ssDone) and (not WizardSilent) and LaunchCheck.Visible and LaunchCheck.Checked then
    ExecAsOriginalUser(ExpandConstant('{app}\{#MyAppExeName}'), '', '', SW_SHOWNORMAL, ewNoWait, ResultCode);
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := False;
  if (DataDirPage <> nil) and (PageID = DataDirPage.ID) then
    Result := FileExists(ExpandConstant('{localappdata}\{#DataFolderName}\config.json'));
end;

function GetDataFolder(Param: string): string;
begin
  Result := DataDirPage.Values[0];
end;


// ----- A running copy of the app -----
// Checked once the user has clicked Install. The app is asked to close through a window message it
// registers under the same name (MainWindow.SetupClose.cs); it answers 1 when it is closing, 2 when
// a task is being edited and it will not. WM_CLOSE would not do: a modal task window would swallow it.
const
  MutexName = 'KanbanTaskBoard-{#Channel}';
  CloseMessageName = 'KanbanTaskBoard.CloseForSetup';
  AppClosing = 1;
  AppRefused = 2;

function RegisterWindowMessage(lpString: String): UINT;
  external 'RegisterWindowMessageW@user32.dll stdcall';

function AppHasExited(): Boolean;
var
  Tries: Integer;
begin
  // Up to 20 seconds: the app backs the task file up as it closes.
  Tries := 0;
  while CheckForMutexes(MutexName) and (Tries < 80) do
  begin
    Sleep(250);
    Tries := Tries + 1;
  end;
  Result := not CheckForMutexes(MutexName);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  MainWindow: HWND;
  Reply: LongInt;
  CloseMessage: UINT;
begin
  Result := '';
  CloseMessage := RegisterWindowMessage(CloseMessageName);

  while CheckForMutexes(MutexName) do
  begin
    if MsgBox('{#MyAppName} is running.' + #13#10#13#10 +
              'Setup can close it for you and then continue. Your tasks are saved as you go, so nothing is lost.' + #13#10#13#10 +
              'Close {#MyAppName} and continue?', mbConfirmation, MB_YESNO) <> IDYES then
    begin
      Result := 'Setup cannot update {#MyAppName} while it is running. Close it, then run Setup again.';
      exit;
    end;

    MainWindow := FindWindowByWindowName('{#MyAppName}');
    Reply := 0;
    if MainWindow <> 0 then
      Reply := SendMessage(MainWindow, CloseMessage, 0, 0);

    if Reply = AppRefused then
    begin
      MsgBox('A task is open in {#MyAppName}.' + #13#10#13#10 +
             'Save or cancel it, then click OK to try again.', mbInformation, MB_OK);
      continue;
    end;

    if (Reply <> AppClosing) or not AppHasExited() then
      MsgBox('{#MyAppName} did not close.' + #13#10#13#10 +
             'Close it yourself, then click OK to try again.', mbInformation, MB_OK);
  end;
end;
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
  begin
    MsgBox('{#MyAppName} has been removed.' + #13#10#13#10 +
      'Your task data was left in place at:' + #13#10 +
      ExpandConstant('{localappdata}\{#DataFolderName}') + #13#10#13#10 +
      'Delete that folder yourself if you no longer need it.',
      mbInformation, MB_OK);
  end;
end;
