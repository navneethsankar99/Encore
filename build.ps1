# Tests Encore, then builds it into the app folder. Your settings there are kept.
# Close Encore first (right-click its icon near the clock, Exit), because Windows locks a running app's files.
$ErrorActionPreference = 'Stop'
if (Get-Process Encore -ErrorAction SilentlyContinue) { throw 'Encore is running. Exit it first, then build again.' }

dotnet test "$PSScriptRoot\Encore.slnx" --nologo -v q
if ($LASTEXITCODE) { throw 'The tests failed, so nothing was built.' }

dotnet publish "$PSScriptRoot\src\Encore" -c Release -r win-x64 --self-contained false -o "$PSScriptRoot\app" --nologo -v q
if ($LASTEXITCODE) { throw 'The build failed.' }
"Built $PSScriptRoot\app\Encore.exe"
