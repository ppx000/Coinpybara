# Biên dịch + chạy công cụ lõi luật ngoài Unity (không cần .NET SDK: dùng Roslyn đi kèm Unity + .NET runtime).
#   powershell -ExecutionPolicy Bypass -File Tools\RulesGolden\run.ps1 sim 3000
#   powershell -ExecutionPolicy Bypass -File Tools\RulesGolden\run.ps1 golden
#   powershell -ExecutionPolicy Bypass -File Tools\RulesGolden\run.ps1 dump random 12
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$repo = Resolve-Path (Join-Path $here '..\..')

# Roslyn của đúng bản Unity dự án đang dùng.
$ver = (Select-String -Path (Join-Path $repo 'ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
$csc = "C:\Program Files\Unity\Hub\Editor\$ver\Editor\Data\DotNetSdkRoslyn\csc.dll"
if (-not (Test-Path $csc)) { throw "Khong thay Roslyn cua Unity $ver tai $csc" }

# .NET runtime 8 mới nhất trên máy.
$rtRoot = 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App'
$rt = Get-ChildItem $rtRoot -Directory | Where-Object { $_.Name -like '8.*' } | Sort-Object { [version]$_.Name } | Select-Object -Last 1
if ($null -eq $rt) { throw "Khong thay .NET runtime 8 trong $rtRoot" }

$bin = Join-Path $here 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null
$refs = 'System.Runtime','System.Collections','System.Linq','System.Console','System.Private.CoreLib','System.Runtime.Extensions',
        'System.IO.Compression','System.Text.Encoding.Extensions','System.Memory' | ForEach-Object { "-r:`"$($rt.FullName)\$_.dll`"" }
$src = @("`"$here\Program.cs`"", "`"$repo\Assets\Scripts\Enums\GameEnums.cs`"")
$src += Get-ChildItem (Join-Path $repo 'Assets\Scripts\Rules') -Filter *.cs | ForEach-Object { "`"$($_.FullName)`"" }
$rsp = @('-target:exe','-nostdlib+','-langversion:9','-nowarn:CS1701,CS1702','-optimize+',"-out:`"$bin\rules.dll`"") + $refs + $src
$rsp | Set-Content -Encoding utf8 "$bin\build.rsp"

& dotnet $csc "@$bin\build.rsp" | Where-Object { $_ -match 'error' }
if ($LASTEXITCODE -ne 0) { throw 'Bien dich loi.' }
'{ "runtimeOptions": { "tfm": "net8.0", "framework": { "name": "Microsoft.NETCore.App", "version": "8.0.0" } } }' |
    Set-Content -Encoding ascii "$bin\rules.runtimeconfig.json"

& dotnet "$bin\rules.dll" @args
exit $LASTEXITCODE
