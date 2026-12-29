# Makes the Microsoft Store package from a published copy of SwipeHop. The Store signs it.
param(
    [Parameter(Mandatory)] [string] $App,
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $Output
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot
$staging = Join-Path $root 'obj\package'
$files = Join-Path $staging 'files'
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
New-Item -ItemType Directory "$files\Assets" | Out-Null

function Invoke-SdkTool([string] $name, [string[]] $arguments) {
    $tool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\$name.exe" |
        Sort-Object { [version] $_.Directory.Parent.Name } | Select-Object -Last 1
    if (!$tool) { throw "$name.exe not found. Install the Windows SDK." }
    $log = & $tool.FullName $arguments
    if ($LASTEXITCODE) { throw "$name failed:`n$($log -join "`n")" }
}

$logo = [System.Drawing.Image]::FromFile("$root\SwipeHop.png")
function Save-Logo([string] $name, [int] $size, [double] $fill = 1) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.InterpolationMode = 'HighQualityBicubic'
    $graphics.PixelOffsetMode = 'HighQuality'
    $inner = $size * $fill
    $graphics.DrawImage($logo, [System.Drawing.RectangleF]::new(($size - $inner) / 2, ($size - $inner) / 2, $inner, $inner))
    $bitmap.Save("$files\Assets\$name.png")
    $graphics.Dispose()
    $bitmap.Dispose()
}
foreach ($scale in 100, 125, 150, 200, 400) {
    Save-Logo "StoreLogo.scale-$scale" (50 * $scale / 100)
    Save-Logo "Square44x44Logo.scale-$scale" (44 * $scale / 100)
    Save-Logo "Square150x150Logo.scale-$scale" (150 * $scale / 100) 0.6
}
# Without the unplated versions, Windows puts the taskbar icon on a coloured square.
foreach ($size in 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256) {
    foreach ($form in 'unplated', 'lightunplated') {
        Save-Logo "Square44x44Logo.targetsize-${size}_altform-$form" $size
    }
}
$logo.Dispose()

$manifest = [xml](Get-Content "$PSScriptRoot\AppxManifest.xml" -Raw -Encoding UTF8)
# The Store only takes numbers, and keeps the fourth for itself.
$manifest.Package.Identity.Version = ($Version -split '-')[0] + '.0'
$manifest.Save("$files\AppxManifest.xml")

$config = "$staging\priconfig.xml"
Invoke-SdkTool makepri @('createconfig', '/cf', $config, '/dq', 'en-US', '/o')
# This would split the icons into separate packages, which only bundles can use.
$settings = [xml](Get-Content $config -Raw)
$packaging = $settings.resources.SelectSingleNode('packaging')
if ($packaging) { [void] $settings.resources.RemoveChild($packaging); $settings.Save($config) }
Invoke-SdkTool makepri @('new', '/pr', $files, '/cf', $config, '/mn', "$files\AppxManifest.xml", '/of', "$files\resources.pri", '/o')

$lines = foreach ($folder in $files, (Resolve-Path $App).Path) {
    Get-ChildItem $folder -Recurse -File | ForEach-Object { '"{0}" "{1}"' -f $_.FullName, $_.FullName.Substring($folder.Length + 1) }
}
@('[Files]') + $lines | Set-Content "$staging\files.txt" -Encoding UTF8
Invoke-SdkTool makeappx @('pack', '/f', "$staging\files.txt", '/p', $Output, '/o')
Write-Output "Made $Output"
