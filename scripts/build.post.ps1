param([string]$Root, [string]$Out, [string]$GameDir)
# Optional: generate the glass texture kit on this machine (Python 3 with Pillow + numpy, and the Windows fonts Segoe UI
# Variable / Segoe Fluent Icons), enable the kit-dependent tests and render build\glass-demo.png with the real widgets.
# Nothing generated here is committed or shipped (build\ is git-ignored).
$ErrorActionPreference = 'Stop'
$kit = Join-Path $Out 'GlassUIKit'
$py = Get-Command python -ErrorAction SilentlyContinue
if (!$py) { 'UI_KIT_SKIPPED (python not found)'; $global:LASTEXITCODE = 0; return }
& python (Join-Path $Root 'tools\make_assets.py') $kit *> $null
if ($LASTEXITCODE -ne 0 -or !(Test-Path (Join-Path $kit 'kit.txt'))) { 'UI_KIT_SKIPPED (make_assets.py failed: pip install pillow numpy)'; $global:LASTEXITCODE = 0; return }
$env:GLASS_KIT_DIR = $kit
'UI_KIT_GENERATED (kit-dependent tests enabled)'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$demo = Join-Path $Out 'GlassDemo.exe'
$res = & $csc /nologo /warn:4 /target:exe /r:System.Drawing.dll "/out:$demo" (Join-Path $Root 'src\GlassUI.cs') (Join-Path $Root 'tools\GlassDemo.cs') 2>&1
if ($LASTEXITCODE -ne 0 -or @($res | Where-Object { $_ -match 'warning CS' }).Count -gt 0) { $res | ForEach-Object { [string]$_ }; throw 'GlassDemo does not compile cleanly' }
& $demo $kit (Join-Path $Out 'glass-demo.png')
if ($LASTEXITCODE -ne 0) { throw 'GlassDemo failed' }
$global:LASTEXITCODE = 0
