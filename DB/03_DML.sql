/* =============================================================
   金融商品喜好紀錄系統 - DML（範例資料）

   可以重複執行，會先清空資料再重新寫入。
   網站的「資料庫設定」只會在資料表沒有資料時執行這份腳本，
   不會蓋掉原本的資料。
   總手續費和總金額已經照規則算好：
     總手續費 = 四捨五入(價格 × 數量 × 手續費率)
     總金額   = 四捨五入(價格 × 數量 + 總手續費)
   ============================================================= */

-- 避免在 SSMS 忘了切換資料庫，把資料寫到系統資料庫
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR (N'目前在系統資料庫中，請先切換到 LikeListDB（或自訂的資料庫）再執行。', 16, 1);
    SET NOEXEC ON;   -- 後面的批次只編譯，不執行
END
GO

SET NOCOUNT ON;

BEGIN TRANSACTION;

DELETE FROM dbo.LikeList;
DELETE FROM dbo.Product;
DELETE FROM dbo.[User];

/* -------------------------------------------------------------
   使用者（系統只給一個人使用，所以只有一位）
   ------------------------------------------------------------- */
INSERT INTO dbo.[User] (UserID, UserName, Email, Account)
VALUES ('A1236456789', N'王o明', 'test@email.com', '1111999666');

/* -------------------------------------------------------------
   產品和喜好清單
   產品流水號由 IDENTITY 產生，所以新增產品後先用
   SCOPE_IDENTITY() 取得流水號，再寫入喜好紀錄。
   ------------------------------------------------------------- */
DECLARE @ProductNo INT;

-- 1000 × 10 = 10,000；手續費 10,000 × 1.5% = 150；總金額 10,150
INSERT INTO dbo.Product (ProductName, Price, FeeRate) VALUES (N'全球科技股票基金', 1000.00, 0.0150);
SET @ProductNo = CAST(SCOPE_IDENTITY() AS INT);
INSERT INTO dbo.LikeList (UserID, ProductNo, PurchaseQuantity, Account, TotalFee, TotalAmount)
VALUES ('A1236456789', @ProductNo, 10, '1111999666', 150, 10150);

-- 35.5 × 1000 = 35,500；手續費 35,500 × 0.14% = 49.7 → 50；總金額 35,550
INSERT INTO dbo.Product (ProductName, Price, FeeRate) VALUES (N'台灣高股息 ETF', 35.50, 0.0014);
SET @ProductNo = CAST(SCOPE_IDENTITY() AS INT);
INSERT INTO dbo.LikeList (UserID, ProductNo, PurchaseQuantity, Account, TotalFee, TotalAmount)
VALUES ('A1236456789', @ProductNo, 1000, '1111999666', 50, 35550);

COMMIT TRANSACTION;
GO

SET NOEXEC OFF;
GO
