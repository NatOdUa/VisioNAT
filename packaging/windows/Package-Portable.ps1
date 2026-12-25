param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$bin = Join-Path $root 'rc_build'
$exe = Join-Path $bin 'VisioNAT.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Build production first.' }
$v = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
if ($v.FileVersion -ne '2.3.0.0' -or $v.ProductVersion -ne '2.3.0') { throw 'Unexpected binary/version' }
$license = Join-Path $root 'LICENSE'
if (!(Test-Path -LiteralPath $license -PathType Leaf)) { throw 'Owner-approved LICENSE required before packaging for distribution.' }
$dst = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $dst -Force | Out-Null
$out = Join-Path $dst 'VisioNAT-2.3.0-windows-portable.zip'
if (Test-Path -LiteralPath $out) { throw 'Do not overwrite existing release artifact.' }
$stage = Join-Path $dst ('stage-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
try {
  foreach($n in @('VisioNAT.exe','app_icon.ico','tray_icon.ico')) { Copy-Item -LiteralPath (Join-Path $bin $n) -Destination $stage }
  foreach($n in @('README.md','README.ru.md','README.uk.md','CHANGELOG.md','LICENSE','THIRD_PARTY_NOTICES.md','SUPPORT.md','PRIVACY.md','SECURITY.md','CONTRIBUTING.md','app_icon.png')) { Copy-Item -LiteralPath (Join-Path $root $n) -Destination $stage }
  $docs = Join-Path $stage 'docs'
  New-Item -ItemType Directory -Path $docs -Force | Out-Null
  Copy-Item -Path (Join-Path $root 'docs\*.md') -Destination $docs
  $screens = Join-Path $stage 'website/assets/screenshots'
  New-Item -ItemType Directory -Path $screens -Force | Out-Null
  foreach($name in @('compact.png','full.png')) { Copy-Item -LiteralPath (Join-Path $root ('website/assets/screenshots/' + $name)) -Destination $screens }
  $docImgs = Join-Path $stage 'docs/images'
  New-Item -ItemType Directory -Path $docImgs -Force | Out-Null
  foreach($name in @('compact.png','full.png')) { Copy-Item -LiteralPath (Join-Path $root ('docs/images/' + $name)) -Destination $docImgs }
  $expected = @(Get-ChildItem -LiteralPath $stage -Recurse -File | ForEach-Object { $_.FullName.Substring($stage.Length+1).Replace('\','/') } | Sort-Object)
  Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $out
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  $z = [IO.Compression.ZipFile]::OpenRead($out)
  try {
    $actual = @($z.Entries | Where-Object { $_.Name } | ForEach-Object { $_.FullName.Replace('\','/') } | Sort-Object)
    if (Compare-Object $expected $actual) { throw 'ZIP allowlist mismatch' }
    foreach($entry in $z.Entries) {
      if (!$entry.Name) { continue }
      $sha = [Security.Cryptography.SHA256]::Create(); $stream = $entry.Open()
      try { $h = [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','') } finally { $stream.Dispose(); $sha.Dispose() }
      if ($h -ne (Get-FileHash -LiteralPath (Join-Path $stage $entry.FullName) -Algorithm SHA256).Hash) { throw 'ZIP member mismatch' }
    }
  } finally { $z.Dispose() }
  $hash = (Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash
  $sum = Join-Path $dst 'VisioNAT-2.3.0-portable-SHA256SUMS.txt'
  if (Test-Path -LiteralPath $sum) { throw 'Checksum output already exists' }
  Set-Content -LiteralPath $sum -Value ($hash + '  ' + [IO.Path]::GetFileName($out)) -Encoding ASCII
  Write-Host $hash
} finally { Remove-Item -LiteralPath $stage -Recurse -Force }
