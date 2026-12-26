Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!include "WordFunc.nsh"
!include "WinVer.nsh"
!define APP "BCUninstaller Modern UI"
!define SRC "bin\publish-AnyCPU-net8.0"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\{f4fef76c-1aa9-441c-af7e-d27f58d898d1}_ModernUI"
Name "${APP} 6.3"
OutFile "BCUninstaller-ModernUI-6.3.0-Modern2-Setup.exe"
InstallDir "$PROGRAMFILES64\${APP}"
RequestExecutionLevel admin
SetCompressor zlib
SetCompressorDictSize 32
SetOverwrite on
VIProductVersion "6.3.0.2"
VIAddVersionKey "ProductName" "${APP}"
VIAddVersionKey "CompanyName" "TrueBeastEmperor (Modern UI fork)"
VIAddVersionKey "FileDescription" "BCUninstaller Modern UI 6.3 Setup (x64)"
VIAddVersionKey "LegalCopyright" "BCUninstaller contributors, Apache License 2.0"
VIAddVersionKey "FileVersion" "6.3.0.2"
!define MUI_ICON "installer\assets\logo.ico"
!define MUI_UNICON "installer\assets\logo.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TEXT "Install the Modern UI fork of BCUninstaller with 75 themes.$\r$\n$\r$\nSetup installs to $INSTDIR and includes Microsoft .NET 8 Desktop Runtime for x64. The runtime installer runs only if required.$\r$\n$\r$\nClose any running copy before continuing."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "${SRC}\Licence.txt"
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\Theme-Gallery.html"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Preview themes in your browser"
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!define MUI_FINISHPAGE_TEXT "Open BCUninstaller Modern UI from the Start menu. Choose View > Appearance > Popular dark to try the new palettes."
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "French"
!insertmacro MUI_LANGUAGE "German"
!insertmacro MUI_LANGUAGE "Polish"
!insertmacro MUI_LANGUAGE "Spanish"
!insertmacro MUI_LANGUAGE "PortugueseBR"
!insertmacro MUI_LANGUAGE "Russian"
!insertmacro MUI_LANGUAGE "Italian"
!insertmacro MUI_LANGUAGE "Dutch"
!insertmacro MUI_LANGUAGE "Slovenian"
!insertmacro MUI_LANGUAGE "Turkish"
!insertmacro MUI_LANGUAGE "Ukrainian"
!insertmacro MUI_LANGUAGE "Hungarian"
!insertmacro MUI_LANGUAGE "Hindi"
!insertmacro MUI_LANGUAGE "Vietnamese"
!insertmacro MUI_LANGUAGE "SimpChinese"

Function .onInit
  ${IfNot} ${IsNativeAMD64}
  ${OrIfNot} ${AtLeastWin10}
    MessageBox MB_OK|MB_ICONSTOP "This build requires Windows 10 or later on an x64 PC."
    Abort
  ${EndIf}
  SetRegView 64
  SetShellVarContext all
FunctionEnd

Section "Desktop runtime"
  StrCpy $4 "$PROGRAMFILES64\dotnet\shared\Microsoft.WindowsDesktop.App"
  FindFirst $0 $1 "$4\8.0.*"
  loop:
    StrCmp $1 "" missing
    IfFileExists "$4\$1\System.Windows.Forms.dll" 0 next
    ${VersionCompare} "$1" "8.0.30" $2
    StrCmp $2 "2" next
    FindClose $0
    Goto ready
  next:
    FindNext $0 $1
    Goto loop
  missing:
    FindClose $0
    InitPluginsDir
    SetOutPath "$PLUGINSDIR"
    File /oname=DesktopRuntime.exe "dotnet.exe"
    DetailPrint "Installing Microsoft .NET Desktop Runtime 8.0.30 (x64)"
    ClearErrors
    ExecWait '"$PLUGINSDIR\DesktopRuntime.exe" /install /passive /norestart' $3
    IfErrors failed
    StrCmp $3 0 ready
    StrCmp $3 3010 reboot
  failed:
    MessageBox MB_ICONSTOP|MB_OK "Unable to install Microsoft .NET 8 Desktop Runtime (x64). Install it from Microsoft and run setup again."
    Abort
  reboot:
    SetRebootFlag true
  ready:
SectionEnd

Section "Modern UI"
  SetOutPath "$INSTDIR"
  File /r /x CleanLogs.bat "${SRC}\*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKLM "${KEY}" "DisplayName" "${APP}"
  WriteRegStr HKLM "${KEY}" "DisplayVersion" "6.3.0.2"
  WriteRegStr HKLM "${KEY}" "DisplayIcon" "$INSTDIR\BCUninstaller.exe"
  WriteRegStr HKLM "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${KEY}" "Publisher" "TrueBeastEmperor (Modern UI fork)"
  WriteRegStr HKLM "${KEY}" "URLInfoAbout" "https://github.com/TrueBeastEmperor/Bulk-Crap-Uninstaller-ModernizedUI"
  WriteRegStr HKLM "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKLM "${KEY}" "NoModify" 1
  WriteRegDWORD HKLM "${KEY}" "NoRepair" 1
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\BCUninstaller.exe"
SectionEnd

Section "Uninstall"
  SetRegView 64
  SetShellVarContext all
  Delete "$SMPROGRAMS\${APP}.lnk"
  !include "files.nsh"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "${KEY}"
SectionEnd
