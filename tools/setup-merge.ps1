# Unity 씬과 프리팹 충돌을 UnityYAMLMerge가 합치도록, 이 저장소의 git에 merge 드라이버를 넣는다.
# 쓰는 법(저장소 폴더에서 한 번): powershell -ExecutionPolicy Bypass -File tools/setup-merge.ps1 ["<UnityYAMLMerge.exe 경로>"]
# 이 파일은 UTF-8 BOM으로 둔다. Windows PowerShell 5.1이 한국어를 바로 읽게 하려는 것이다.
param([string]$MergePath)

$version = '6000.7.0f1'
$tail = 'Editor\Data\Tools\UnityYAMLMerge.exe'

# 찾는 차례: 인자 > Program Files > Program Files (x86) > Unity Hub의 다른 설치 폴더
$candidates = @()
if ($MergePath) { $candidates += $MergePath }
if ($env:ProgramFiles) { $candidates += Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\$tail" }
if (${env:ProgramFiles(x86)}) { $candidates += Join-Path ${env:ProgramFiles(x86)} "Unity\Hub\Editor\$version\$tail" }
if ($env:APPDATA) {
    $hubConfig = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path -LiteralPath $hubConfig -PathType Leaf) {
        $raw = (Get-Content -LiteralPath $hubConfig -Raw)
        $secondary = $null
        try { $secondary = $raw | ConvertFrom-Json } catch { $secondary = $raw.Trim().Trim('"') }
        if ($secondary) { $candidates += Join-Path $secondary "$version\$tail" }
    }
}

$found = $null
foreach ($c in $candidates) {
    if ($c -and (Test-Path -LiteralPath $c -PathType Leaf)) { $found = (Resolve-Path -LiteralPath $c).Path; break }
}
if (-not $found) {
    Write-Output 'UnityYAMLMerge.exe를 찾지 못했습니다. 경로를 넣어 다시 돌리세요: tools/setup-merge.ps1 "<UnityYAMLMerge.exe 경로>"'
    exit 1
}

# git에는 경로를 / 로 쓴다.
$driver = '"' + ($found -replace '\\', '/') + '" merge -h -p --force %O %B %A %A'

# Windows PowerShell 5.1(과 Legacy 모드)은 인자 속 따옴표를 그대로 넘기지 않으니 \" 로 막아 준다.
$legacy = ($PSVersionTable.PSVersion -lt [version]'7.3') -or ((Get-Variable PSNativeCommandArgumentPassing -ValueOnly -ErrorAction SilentlyContinue) -eq 'Legacy')
$driverArg = if ($legacy) { $driver -replace '"', '\"' } else { $driver }

# 이 스크립트가 있는 저장소(tools의 위 폴더)에만 넣는다.
$repo = Split-Path -Parent $PSScriptRoot
git -C $repo config --local merge.unityyamlmerge.name 'Unity SmartMerge (UnityYAMLMerge)'
if ($LASTEXITCODE -ne 0) { exit 1 }
git -C $repo config --local merge.unityyamlmerge.driver $driverArg
if ($LASTEXITCODE -ne 0) { exit 1 }

# 넣은 두 값을 찍는다.
git -C $repo config --local --get merge.unityyamlmerge.name
git -C $repo config --local --get merge.unityyamlmerge.driver
