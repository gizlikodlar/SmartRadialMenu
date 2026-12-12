param(
    [string]$GameDir = "${env:ProgramFiles(x86)}\Steam\steamapps\common\TheLongDark",
    [string]$Compiler,
    [string]$RuntimeDir = "$env:ProgramFiles\dotnet\shared\Microsoft.NETCore.App\6.0.36",
    [string]$OutputDir = (Join-Path $PSScriptRoot 'dist')
)

$ErrorActionPreference = 'Stop'
$projectPath = Join-Path $PSScriptRoot 'SmartRadialMenu.csproj'
$output = $OutputDir
if (!$Compiler) {
    & dotnet build $projectPath -c Release -o $output "-p:GameDir=$GameDir"
    if ($LASTEXITCODE) { throw "Build failed with exit code $LASTEXITCODE." }
    return
}

[xml]$project = Get-Content -LiteralPath $projectPath -Raw
$properties = $project.Project.PropertyGroup
$version = $properties.Version
$loaderNames = $project.Project.ItemGroup.LoaderReference.Include -split ';'
$gameNames = $project.Project.ItemGroup.GameReference.Include -split ';'
$references = @(
    'System.Private.CoreLib', 'System.Runtime', 'System.Collections', 'System.Console',
    'System.IO.FileSystem', 'System.Text.Json', 'netstandard'
) | ForEach-Object { Join-Path $RuntimeDir "$_.dll" }
$references += $loaderNames | ForEach-Object { Join-Path $GameDir "MelonLoader\net6\$_.dll" }
$references += $gameNames | ForEach-Object { Join-Path $GameDir "MelonLoader\Il2CppAssemblies\$_.dll" }
foreach ($reference in $references) {
    if (!(Test-Path -LiteralPath $reference)) { throw "Missing reference: $reference" }
}

$obj = Join-Path $PSScriptRoot 'obj'
New-Item -ItemType Directory -Force -Path $obj, $output | Out-Null
$metadata = Join-Path $obj 'AssemblyInfo.cs'
@"
using System.Reflection;
[assembly: AssemblyVersion("$version.0")]
[assembly: AssemblyFileVersion("$version.0")]
[assembly: AssemblyInformationalVersion("$version")]
"@ | Set-Content -LiteralPath $metadata -Encoding UTF8
$options = $references | ForEach-Object { "/reference:$_" }
$source = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' | ForEach-Object FullName
$dll = Join-Path $output 'SmartRadialMenu.dll'
& dotnet $Compiler /nologo /noconfig /nostdlib+ /target:library /langversion:10 /optimize+ /deterministic+ /warnaserror+ "/out:$dll" @options $metadata @source
if ($LASTEXITCODE) { throw "Build failed with exit code $LASTEXITCODE." }
Get-Item -LiteralPath $dll
