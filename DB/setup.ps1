<#
    手動建立資料庫，會依序執行 00 到 03 的腳本。
    要先安裝 sqlcmd（安裝 SQL Server 或 SSMS 時通常會一起裝）。

    平常不需要執行這個腳本，在網站的「資料庫設定」頁面輸入
    SQL Server 位置和帳號密碼，系統就會自動建立資料庫。
    想手動建置，或想把範例資料還原時才會用到。

    注意：03_DML.sql 會先清空資料表，再重新寫入範例資料。

    用法：
      .\setup.ps1                                       # 本機預設執行個體，Windows 驗證
      .\setup.ps1 -Server ".\SQLEXPRESS"                # 指定執行個體
      .\setup.ps1 -Server "localhost" -User sa -Password "你的密碼"   # SQL 驗證
#>
param(
    [string]$Server = ".",
    [string]$User,
    [string]$Password
)

$ErrorActionPreference = "Stop"

$database = "LikeListDB"

# 第一個腳本會建立資料庫，所以在 master 執行，其他的在 LikeListDB 執行
$scripts = @(
    @{ File = "00_CreateDatabase.sql";   Database = "master" },
    @{ File = "01_DDL.sql";              Database = $database },
    @{ File = "02_StoredProcedures.sql"; Database = $database },
    @{ File = "03_DML.sql";              Database = $database }
)

foreach ($script in $scripts) {
    $path = Join-Path $PSScriptRoot $script.File
    Write-Host "執行 $($script.File) ..."

    # -d：在哪個資料庫執行
    # -b：SQL 發生錯誤時，結束碼不是 0
    # -f 65001：用 UTF-8 讀取腳本，中文才不會變亂碼
    # -C：信任伺服器憑證，因為本機沒有正式的憑證
    $sqlcmdArgs = @("-S", $Server, "-d", $script.Database, "-b", "-f", "65001", "-C", "-i", $path)

    if ($User) {
        $sqlcmdArgs += @("-U", $User, "-P", $Password)
    }
    else {
        $sqlcmdArgs += "-E"
    }

    & sqlcmd @sqlcmdArgs
    if ($LASTEXITCODE -ne 0) {
        throw "$($script.File) 執行失敗，請檢查上方的錯誤訊息。"
    }
}

Write-Host "資料庫 $database 建立完成。"
Write-Host "開啟網站後，在「資料庫設定」輸入同一台 SQL Server 與資料庫名稱 $database，即可沿用這裡建立的資料。"
