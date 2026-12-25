# Run only in an isolated, clean candidate worktree. No native GDI or external publication.
param(
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$ISCC,
    [switch]$ApprovePMv2,
    [switch]$ApprovePublicEndpoints
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$dst = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $dst) { throw 'Use a new evidence directory; do not overwrite.' }
if (!(Test-Path -LiteralPath (Join-Path $root '.git'))) { throw 'Run in clean isolated Git worktree.' }
Set-Location $root
$dirty = @(git status --porcelain)
if ($LASTEXITCODE -ne 0 -or $dirty.Count -ne 0) { throw 'Commit and verify candidate changes first; worktree must be clean.' }
if ((Test-Path -LiteralPath (Join-Path $root 'profiles.ini')) -or (Test-Path -LiteralPath (Join-Path $root 'profiles.dev.ini'))) { throw 'Personal configuration suspected: use an isolated worktree.' }
New-Item -ItemType Directory -Path $dst | Out-Null
$log = Join-Path $dst 'logs'
New-Item -ItemType Directory -Path $log | Out-Null
git rev-parse HEAD | Set-Content -LiteralPath (Join-Path $dst 'git_head.txt')
$codes = [ordered]@{}
function Run-Step([string]$Name,[string]$Command) {
    Write-Host "=== $Name ==="
    # cmd capture keeps native stdout/stderr in the same raw log, including build failures.
    & cmd.exe /d /c "$Command 2>&1" | Tee-Object -FilePath (Join-Path $log ($Name + '.log'))
    $codes[$Name] = $LASTEXITCODE
    $codes | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $log 'exit_codes.json') -Encoding UTF8
}
$flags = ''
if ($ApprovePMv2) { $flags += ' --pmv2-approved' }
if ($ApprovePublicEndpoints) { $flags += ' --public-approved' }
Run-Step '01_build_prod' ("call build_windows.bat" + $flags)
Run-Step '02_build_dev' 'call build_v22_dev.bat'
$steps = @(
    'build_v22_diagnostics_tools','run_stage_final_tests','run_stage3b_dpi_tests',
    'run_stage3_lifecycle_tests','run_stage2_ui_tests','run_stage1_safety_tests',
    'run_v22_dev_tests','run_v22_dev_tests','run_v220_rc_tests',
    'run_project_info_tests','run_update_check_tests','run_stage_v23_tests'
)
$i = 3
foreach ($step in $steps) { Run-Step ('{0:D2}_{1}' -f $i,$step) ('call tests\'+$step+'.bat'); $i++ }
if (@($codes.Values | Where-Object { $_ -ne 0 }).Count -ne 0) { throw 'Build/regression failure. Logs preserved; no packages produced.' }
$artifacts = Join-Path $dst 'artifacts'
New-Item -ItemType Directory -Path $artifacts | Out-Null
& (Join-Path $root 'packaging/windows/Package-Portable.ps1') -OutputDirectory $artifacts
if (!$ISCC -or !(Test-Path -LiteralPath $ISCC -PathType Leaf)) { throw 'Pass the installed Inno Setup ISCC.exe path; setup not built.' }
Run-Step '15_setup' ('"'+$ISCC+'" /O"'+$artifacts+'" "'+(Join-Path $root 'packaging/windows/VisioNAT.iss')+'"')
if ($codes['15_setup'] -ne 0) { throw 'Installer compile failed.' }
$exe = Join-Path $root 'rc_build/VisioNAT.exe'
$sha = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
foreach ($alias in @('NatVision.exe','GameColorControl.exe')) {
    if ((Get-FileHash -LiteralPath (Join-Path $root ('rc_build/'+$alias)) -Algorithm SHA256).Hash -ne $sha) { throw 'Alias mismatch.' }
}
$setup = Join-Path $artifacts 'VisioNAT-2.3.0-windows-setup.exe'
$portable = Join-Path $artifacts 'VisioNAT-2.3.0-windows-portable.zip'
$entries = foreach($file in @($setup,$portable)) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing artifact $file" }
    $item = Get-Item -LiteralPath $file
    [ordered]@{kind= $(if($item.Extension -eq '.exe'){'setup'}else{'portable'}); size=$item.Length; sha256=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLower()}
}
[ordered]@{version='2.3.0';assets=@($entries)} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $dst 'release-assets.json') -Encoding UTF8
Get-ChildItem -LiteralPath $artifacts -File | Sort-Object Name | ForEach-Object {
    (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash + '  ' + $_.Name
} | Set-Content -LiteralPath (Join-Path $dst 'artifact-SHA256SUMS.txt') -Encoding ASCII
Write-Host 'Offline build/tests/packages complete. Native Windows/installer/website and owner gates are still required.'
