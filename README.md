# 金融商品喜好紀錄系統

用來記錄有興趣的金融商品，並自動計算總手續費用和預計扣款總金額。喜好商品可以新增、查詢、修改和刪除，資料庫在第一次使用時直接從網頁設定。

使用 C#、ASP.NET Core MVC（.NET 10）、Razor、Bootstrap 5 和 SQL Server，資料透過 Stored Procedure 存取。

![喜好清單](docs/images/list-desktop.png)

## 文件

- [系統開發報告](docs/系統開發報告.md)：需求、設計、題目要求對照、測試紀錄
- [程式規格書](docs/程式規格書.md)：每個類別、方法和 Stored Procedure 的說明
- [規格報告書（PDF）](docs/金融商品喜好紀錄系統_規格報告書.pdf)：以上兩份合併成一個檔案，方便下載和列印

## 系統架構

```mermaid
flowchart LR
    Browser["瀏覽器"] -- "HTTP" --> Web["Web Server<br/>LikeList.Web<br/>MVC + Razor + Bootstrap"]
    Web -- "HTTP / JSON" --> Api["Application Server<br/>LikeList.Api<br/>展示層 / 業務層 / 資料層 / 共用層"]
    Api -- "Stored Procedure" --> DB[("SQL Server")]
```

Web Server 只負責畫面，資料都向 Application Server 取得，只有 Application Server 會連到資料庫。

```
├─ DB/                         DDL、Stored Procedure、DML、手動建置腳本
├─ src/
│  ├─ LikeList.Web/            Web Server
│  ├─ LikeList.Api/            Application Server：API Controller（展示層）
│  ├─ LikeList.Service/        業務層
│  ├─ LikeList.Repository/     資料層
│  └─ LikeList.Common/         共用層
├─ tests/
│  └─ LikeList.Tests/          單元測試、API 測試、整合測試
├─ docs/                       開發報告、程式規格書、規格報告書與畫面截圖
├─ requirement.txt             前端套件清單，執行前要先下載
└─ start.ps1                   同時啟動 API 與網站
```

## 執行方式

執行前要先安裝 [.NET 10 SDK](https://dotnet.microsoft.com/download) 和 SQL Server 2016 SP1 以上的版本（Express 也可以）。

### 1. 下載套件

前端套件（Bootstrap、jQuery 等）的檔案太多，所以 repo 和壓縮檔裡都沒有放，只把需要的套件列在 `requirement.txt`，執行前要先下載。

下載[壓縮檔](https://github.com/Kailunkong0720/20261218/raw/main/financial-product-like-list.zip)並解壓縮（或是直接 clone 這個 repo），在有 `requirement.txt` 的資料夾打開 PowerShell，執行：

```powershell
curl.exe -K requirement.txt
```

這個指令只需要執行一次。完成後會列出 5 個檔案，前面都是 `200` 就代表下載成功。C# 的套件在編譯時會自動下載，不用另外安裝。

### 2. 啟動

在同一個資料夾執行：

```powershell
powershell -ExecutionPolicy Bypass -File .\start.ps1
```

Windows 預設不能執行從網路下載的 `.ps1`，所以要加上 `-ExecutionPolicy Bypass`，只對這一次執行有效。

腳本會先編譯，第一次要從網路下載 C# 的套件，會比較久。完成後會開兩個視窗，分別執行 API 和網站，並自動打開瀏覽器。要停止時，把這兩個視窗關掉就好。

也可以自己開兩個終端機執行：

```powershell
dotnet run --project src/LikeList.Api
```

```powershell
dotnet run --project src/LikeList.Web
```

| 程式 | 網址 |
|---|---|
| 網站（Web Server） | http://localhost:5081 |
| API（Application Server） | http://localhost:5091/api/setup |

API 的網址有改的話，`src/LikeList.Web/appsettings.json` 的 `LikeListApi:BaseUrl` 也要一起改。

### 3. 設定資料庫（第一次使用）

第一次打開網站會進入「資料庫設定」頁面。輸入 SQL Server 位置和密碼後按「開始設定」，程式會建立資料庫、資料表和 Stored Procedure，並匯入範例資料。

SQL Server 裝在同一台電腦時，位置填 `.`（Express 版填 `.\SQLEXPRESS`），選 Windows 驗證就不用輸入密碼。

![資料庫設定](docs/images/setup.png)

| 欄位 | 說明 |
|---|---|
| SQL Server 位置 | 例如 `192.168.1.10`、`192.168.1.10\SQLEXPRESS`、`192.168.1.10,1433` |
| 驗證方式 | SQL Server 驗證要輸入帳號密碼；Windows 驗證不用輸入，會使用執行 API 的 Windows 帳號 |
| 資料庫名稱 | 預設 `LikeListDB`，已經存在時會沿用裡面的資料 |
| 匯入範例資料 | 只在資料表沒有資料時匯入 |

連不上時，先檢查這幾項：

- 使用 SQL Server 驗證時，要啟用「SQL Server 及 Windows 驗證模式」。
- 連到其他電腦時，要開啟 TCP/IP 和防火牆的連接埠（預設 1433）。
- 帳號要有建立資料庫的權限（例如 `dbcreator`）。沒有的話，請管理員先建好資料庫，再給這個帳號 `db_owner` 權限。

連線設定會加密存在 `src/LikeList.Api/App_Data/database.json`，設定完成後不能從網頁修改。要換資料庫的話，先停止 API，刪除這個檔案再重新啟動。

### 手動建立資料庫

資料庫也可以先用腳本建立。第一個指令使用本機的 SQL Server 和 Windows 驗證，第二個使用 SQL Server 驗證。

> 注意：`setup.ps1` 會清空 `LikeListDB` 的資料表，再重新寫入範例資料。

```powershell
powershell -ExecutionPolicy Bypass -File .\DB\setup.ps1
```

```powershell
powershell -ExecutionPolicy Bypass -File .\DB\setup.ps1 -Server "localhost" -User sa -Password "你的密碼"
```

建好之後還是要在「資料庫設定」頁輸入同一台 SQL Server 和 `LikeListDB`，網站才知道要連到哪裡。

## API

API 清單和錯誤格式寫在[系統開發報告 4.3](docs/系統開發報告.md#43-api-設計)，也可以用 `src/LikeList.Api/LikeList.Api.http` 直接測試。

## 測試

```powershell
dotnet test
```

資料庫整合測試需要先建好 `LikeListDB` 並設定環境變數，沒有設定就會略過：

```powershell
$env:LIKELIST_TEST_DB = "Server=.;Database=LikeListDB;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet test
```
