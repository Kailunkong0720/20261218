<#
    同時啟動 API 和網站，各開一個視窗，關掉視窗就會停止。
    第一次執行前，要先用 curl.exe -K requirement.txt 下載前端套件。

    用法：
      .\start.ps1              # 啟動後自動開啟瀏覽器
      .\start.ps1 -NoBrowser   # 不開瀏覽器
#>
param(
    [switch]$NoBrowser
)

$ErrorActionPreference = "Stop"

$apiUrl = "http://localhost:5091"
$webUrl = "http://localhost:5081"

# 檢查前端套件有沒有下載
$packageFiles = Select-String -Path "$PSScriptRoot\requirement.txt" -Pattern '^output = "(.+)"' |
    ForEach-Object { Join-Path $PSScriptRoot $_.Matches[0].Groups[1].Value }
if ($packageFiles | Where-Object { -not (Test-Path $_) }) {
    Write-Host "還沒有下載前端套件，請先執行：curl.exe -K requirement.txt"
    exit 1
}

# 先編譯一次，不然兩個程式同時編譯會互相鎖住檔案
Write-Host "編譯方案 ..."
dotnet build "$PSScriptRoot\LikeList.sln" --nologo --verbosity quiet
if ($LASTEXITCODE -ne 0) {
    throw "編譯失敗，請檢查上方的錯誤訊息。"
}

# 先啟動 API，再啟動網站
Start-Process powershell -WorkingDirectory $PSScriptRoot -ArgumentList @(
    "-NoExit", "-Command", "dotnet run --project src/LikeList.Api --launch-profile http --no-build")

Start-Process powershell -WorkingDirectory $PSScriptRoot -ArgumentList @(
    "-NoExit", "-Command", "dotnet run --project src/LikeList.Web --launch-profile http --no-build")

Write-Host ""
Write-Host "Application Server（API）：$apiUrl/api/setup"
Write-Host "Web Server（網站）       ：$webUrl"
Write-Host "第一次使用時，網站會先進入「資料庫設定」頁面。"

if ($NoBrowser) {
    return
}

# 等網站可以連線再開瀏覽器，最多等 60 秒
Write-Host ""
Write-Host "等待網站啟動 ..."
for ($i = 0; $i -lt 60; $i++) {
    try {
        Invoke-WebRequest $webUrl -UseBasicParsing -TimeoutSec 2 | Out-Null
        Start-Process $webUrl
        return
    }
    catch {
        Start-Sleep -Seconds 1
    }
}

Write-Host "網站在 60 秒內沒有回應，請查看另外兩個視窗的訊息。"
