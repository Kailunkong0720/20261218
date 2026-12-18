/* =============================================================
   金融商品喜好紀錄系統 - DDL（建立資料表）

   資料表會建在目前連線的資料庫，腳本沒有寫死資料庫名稱。
   網站的「資料庫設定」會自動執行這份腳本。
   手動執行時，先執行 00_CreateDatabase.sql，再切換到 LikeListDB。

   可以重複執行，已經存在的資料表會略過，不會刪除資料。
   ============================================================= */

-- 避免在 SSMS 忘了切換資料庫，把資料表建到系統資料庫
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR (N'目前在系統資料庫中，請先切換到 LikeListDB（或自訂的資料庫）再執行。', 16, 1);
    SET NOEXEC ON;   -- 後面的批次只編譯，不執行
END
GO

/* -------------------------------------------------------------
   使用者
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.[User]', N'U') IS NULL
CREATE TABLE dbo.[User]
(
    UserID      VARCHAR(20)     NOT NULL,   -- 使用者 ID，例：A1236456789
    UserName    NVARCHAR(50)    NOT NULL,   -- 使用者名稱
    Email       VARCHAR(100)    NOT NULL,   -- 聯絡電子信箱
    Account     VARCHAR(20)     NOT NULL,   -- 預設扣款帳號
    CONSTRAINT PK_User PRIMARY KEY (UserID)
);
GO

/* -------------------------------------------------------------
   產品資料
   產品名稱、價格和費率是使用者新增喜好時自己輸入的，
   所以一筆喜好紀錄對應一筆產品（1 對 1）。
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Product', N'U') IS NULL
CREATE TABLE dbo.Product
(
    [No]        INT IDENTITY(1, 1) NOT NULL,    -- 產品流水號
    ProductName NVARCHAR(100)   NOT NULL,       -- 產品名稱
    Price       DECIMAL(18, 2)  NOT NULL,       -- 產品價格
    FeeRate     DECIMAL(6, 4)   NOT NULL,       -- 手續費率，0.01 代表 1%
    CONSTRAINT PK_Product PRIMARY KEY ([No]),
    CONSTRAINT CK_Product_Price   CHECK (Price > 0),
    CONSTRAINT CK_Product_FeeRate CHECK (FeeRate >= 0 AND FeeRate <= 1)
);
GO

/* -------------------------------------------------------------
   喜好清單
   金額以新台幣元為單位，四捨五入到整數。
   ------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.LikeList', N'U') IS NULL
CREATE TABLE dbo.LikeList
(
    SN                  INT IDENTITY(1, 1) NOT NULL,    -- 流水序號
    UserID              VARCHAR(20)     NOT NULL,       -- 所屬使用者
    ProductNo           INT             NOT NULL,       -- 對應的產品流水號
    PurchaseQuantity    INT             NOT NULL,       -- 購買數量
    Account             VARCHAR(20)     NOT NULL,       -- 這筆預計扣款的帳號
    TotalFee            DECIMAL(18, 0)  NOT NULL,       -- 總手續費用（台幣）
    TotalAmount         DECIMAL(18, 0)  NOT NULL,       -- 預計扣款總金額（台幣）
    CreateTime          DATETIME2(0)    NOT NULL CONSTRAINT DF_LikeList_CreateTime DEFAULT (SYSDATETIME()),
    UpdateTime          DATETIME2(0)    NULL,
    CONSTRAINT PK_LikeList PRIMARY KEY (SN),
    CONSTRAINT FK_LikeList_User    FOREIGN KEY (UserID)    REFERENCES dbo.[User] (UserID),
    CONSTRAINT FK_LikeList_Product FOREIGN KEY (ProductNo) REFERENCES dbo.Product ([No]),
    CONSTRAINT CK_LikeList_PurchaseQuantity CHECK (PurchaseQuantity > 0)
);
GO

-- 清單都是用使用者查詢，所以加上索引
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_LikeList_UserID' AND object_id = OBJECT_ID(N'dbo.LikeList'))
    CREATE INDEX IX_LikeList_UserID ON dbo.LikeList (UserID);
GO

SET NOEXEC OFF;
GO
