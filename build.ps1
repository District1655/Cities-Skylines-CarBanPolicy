# CarBanPolicy 一键编译 + 部署
# 用法：
#   pwsh -File .\build.ps1
#   pwsh -File .\build.ps1 -GameDir "D:\Steam\steamapps\common\Cities_Skylines"
# 可选环境变量：CS_GAME（游戏目录）、CS_HARMONY（Harmony dll 路径）

param(
    [string]$GameDir = $env:CS_GAME
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

if (-not $GameDir) {
    $GameDir = 'D:\Program Files\Steam\steamapps\common\Cities_Skylines'
}
if (-not (Test-Path $GameDir)) {
    throw "找不到游戏目录：$GameDir（用 -GameDir 指定）"
}

$managed = Join-Path $GameDir 'Cities_Data\Managed'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

# Harmony：优先用环境变量，否则在工坊目录里找版本号最高的 impostor
$harmony = $env:CS_HARMONY
if (-not $harmony) {
    $ws = Join-Path (Split-Path -Parent (Split-Path -Parent $GameDir)) 'workshop\content\255710'
    if (Test-Path $ws) {
        $harmony = Get-ChildItem $ws -Recurse -Filter '0Harmony_*_impostor.dll' -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName
    }
}
if (-not $harmony -or -not (Test-Path $harmony)) {
    throw "找不到 Harmony（0Harmony_*_impostor.dll），可订阅 Harmony 2.2.2 或用 -CS_HARMONY 指定"
}

$out = Join-Path $here 'CarBanPolicy.dll'

# 用游戏自带的 .NET 3.5 配置文件引用，保证产物能在 Unity/Mono 下加载
& $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ /codepage:65001 /out:"$out" `
    /reference:"$managed\mscorlib.dll" `
    /reference:"$managed\System.dll" `
    /reference:"$managed\System.Core.dll" `
    /reference:"$managed\Assembly-CSharp.dll" `
    /reference:"$managed\ICities.dll" `
    /reference:"$managed\UnityEngine.dll" `
    /reference:"$managed\ColossalManaged.dll" `
    /reference:"$harmony" `
    (Get-ChildItem -LiteralPath $here -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })

if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }

# 部署到本地模组目录
$modDir = Join-Path $env:LOCALAPPDATA 'Colossal Order\Cities_Skylines\Addons\Mods\CarBanPolicy'
New-Item -ItemType Directory -Force -Path $modDir | Out-Null
Copy-Item $out $modDir -Force
Write-Host "OK -> $modDir"
