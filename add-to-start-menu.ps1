# Adds Encore to the Start menu. Add -StartWithWindows to also open it when you sign in.
# Run with -Remove to take both away again.
param([switch]$StartWithWindows, [switch]$Remove)
$ErrorActionPreference = 'Stop'
$exe = "$PSScriptRoot\app\Encore.exe"
$startMenu = Join-Path ([Environment]::GetFolderPath('Programs')) 'Encore.lnk'
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'Encore.lnk'

if ($Remove) { $startMenu, $startup | Where-Object { Test-Path $_ } | Remove-Item; 'Removed.'; return }
if (-not (Test-Path $exe)) { throw 'Build Encore first with build.ps1.' }

$shell = New-Object -ComObject WScript.Shell
foreach ($path in @($startMenu) + @($startup | Where-Object { $StartWithWindows })) {
    $link = $shell.CreateShortcut($path)
    $link.TargetPath = $exe
    $link.WorkingDirectory = Split-Path $exe
    $link.Description = 'Synced lyrics and a music island'
    $link.Save()
    "Added $path"
}
