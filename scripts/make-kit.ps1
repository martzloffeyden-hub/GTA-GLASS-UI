param([Parameter(Mandatory = $true)][string]$Out, [string]$Python = 'python')
$ErrorActionPreference = 'Stop'
# Builds the glass UI texture kit into -Out (a folder that your mod then loads, for example <GTA V>\scripts\MyModUI).
# Needs Python 3 with Pillow and numpy (pip install pillow numpy) and the Windows fonts Segoe UI Variable and Segoe Fluent
# Icons: the text and icon PNGs are rasterised from them on THIS machine and are never redistributed.
$root = Split-Path $PSScriptRoot -Parent
& $Python (Join-Path $root 'tools\make_assets.py') $Out
if ($LASTEXITCODE) { throw 'make_assets.py failed (pip install pillow numpy)' }
"KIT_OK $Out ($((Get-ChildItem $Out -Recurse -File).Count) files)"
