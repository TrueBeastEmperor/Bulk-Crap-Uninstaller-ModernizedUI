param([switch]$AppearanceOnly)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force evidence | Out-Null
$setup = "$env:RUNNER_TEMP\setup.exe"
$url = 'https://github.com/TrueBeastEmperor/Bulk-Crap-Uninstaller-ModernizedUI/releases/download/v6.3.0-modern.2/BCUninstaller-ModernUI-6.3.0-Modern2-Setup.exe'
curl.exe -fsSL --retry 3 $url -o $setup
if ($LASTEXITCODE -or (Get-FileHash $setup).Hash -ne '454d8cbb9e243770c6fa2db1cb23ce1816560e9dfdcafaa067a3a1c3ede691d4') { throw 'Incorrect release asset' }
$dir = "$env:ProgramFiles\BCUninstaller Modern UI"
$exe = "$dir\BCUninstaller.exe"
if (Test-Path $exe) { throw 'Expected a clean runner' }
$installer = Start-Process $setup -ArgumentList '/S' -PassThru
if (!$installer.WaitForExit(180000) -or $installer.ExitCode -notin 0,3010) { throw "Setup failed $($installer.ExitCode)" }
$reg = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{f4fef76c-1aa9-441c-af7e-d27f58d898d1}_ModernUI'
if ($reg.InstallLocation -ne $dir) { throw 'Incorrect install path' }
foreach ($path in @($exe,"$dir\Uninstall.exe","$dir\BCUninstaller.dll","$env:ProgramData\Microsoft\Windows\Start Menu\Programs\BCUninstaller Modern UI.lnk")) {
    if (!(Test-Path $path)) { throw "Missing $path" }
}
Get-FileHash "$dir\BCUninstaller.dll" | Format-List
dotnet --list-runtimes
Add-Type -AssemblyName System.Windows.Forms,System.Drawing,UIAutomationClient,UIAutomationTypes
function Save-Screen($name) {
    $bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object Drawing.Bitmap($bounds.Width,$bounds.Height)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen(0,0,0,0,$bmp.Size)
    $bmp.Save("$pwd\evidence\$name.png")
    $g.Dispose()
    $bmp.Dispose()
}
# Skip welcome prompts and network features for a repeatable, unattended startup.
@'
<Settings><MiscVersion>6.3.0.0</MiscVersion><AppearanceMode>Dracula</AppearanceMode><MiscFirstRun>False</MiscFirstRun><MiscCheckForUpdates>False</MiscCheckForUpdates><MiscSendStatistics>False</MiscSendStatistics><MiscUserRatings>False</MiscUserRatings><MiscFeedbackNagNeverShow>True</MiscFeedbackNagNeverShow><ScanDrives>False</ScanDrives></Settings>
'@ | Set-Content "$dir\BCUninstaller.settings" -Encoding UTF8
if ($AppearanceOnly) { return }
$p = Start-Process $exe -WorkingDirectory $dir -PassThru
try {
    $deadline = (Get-Date).AddMinutes(8)
    $scope = [Windows.Automation.TreeScope]::Descendants
    $menuType = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::MenuItem)
    $progress = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::AutomationIdProperty,'label2')
    while ((Get-Date) -lt $deadline) {
        Start-Sleep 5
        $p.Refresh()
        if (!(Test-Path evidence/splash.png)) { Save-Screen splash }
        if ($p.HasExited) { throw "Exited early $($p.ExitCode)" }
        Write-Host "$($p.MainWindowTitle) responding=$($p.Responding)"
        if ($p.MainWindowTitle -like 'Bulk Crap Uninstaller*' -and $p.Responding) {
            $root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            $items = $root.FindAll($scope, $menuType)
            $view = $items | Where-Object { $_.Current.AutomationId -eq 'viewToolStripMenuItem' -or $_.Current.Name -match '^&?View$' } | Select-Object -First 1
            if ($view -and $view.Current.IsEnabled) { break }
            $status = $root.FindFirst($scope, $progress)
            Write-Host "Scanning $($status.Current.Name) | Menus $($items.Current.Name)"
        }
    }
    Save-Screen main
    if (!$view -or !$view.Current.IsEnabled) { throw 'View menu not ready' }
    Write-Host "Main window ready with enabled View menu"
    if (!$p.CloseMainWindow() -or !$p.WaitForExit(30000) -or $p.ExitCode -ne 0) { throw 'Failed to close normally' }
    Write-Host 'Installed, launched and closed successfully'
} finally {
    Save-Screen final
    Get-ChildItem $dir -Filter '*.log' | ForEach-Object { Get-Content $_.FullName -Tail 40 -ErrorAction Continue }
    if (!$p.HasExited) { $p.Kill() }
}
