-- Stored Procedure，值都用參數傳入，沒有動態 SQL
-- 每支只改一張表，Transaction 由程式控制

-- 避免忘了切換資料庫，建到 master 裡
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR (N'目前在系統資料庫中，請先切換到 LikeListDB（或自訂的資料庫）再執行。', 16, 1);
    SET NOEXEC ON;   -- 後面的都不執行
END
GO

-- 取得所有使用者
CREATE OR ALTER PROCEDURE dbo.usp_User_GetAll
AS
BEGIN
    SET NOCOUNT ON;

    SELECT UserID, UserName, Email, Account
    FROM dbo.[User]
    ORDER BY UserID;
END
GO

-- 用 ID 取得一位使用者
CREATE OR ALTER PROCEDURE dbo.usp_User_GetById
    @UserID VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT UserID, UserName, Email, Account
    FROM dbo.[User]
    WHERE UserID = @UserID;
END
GO

-- 取得某位使用者的喜好清單
CREATE OR ALTER PROCEDURE dbo.usp_LikeList_GetByUser
    @UserID VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  L.SN,
            L.UserID,
            U.UserName,
            U.Email,
            L.ProductNo,
            P.ProductName,
            P.Price,
            P.FeeRate,
            L.PurchaseQuantity,
            L.Account,
            L.TotalFee,
            L.TotalAmount
    FROM dbo.LikeList AS L
    INNER JOIN dbo.Product AS P ON P.[No] = L.ProductNo
    INNER JOIN dbo.[User]  AS U ON U.UserID = L.UserID
    WHERE L.UserID = @UserID
    ORDER BY L.SN;
END
GO

-- 用流水序號取得一筆喜好紀錄
CREATE OR ALTER PROCEDURE dbo.usp_LikeList_GetBySN
    @SN INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  L.SN,
            L.UserID,
            U.UserName,
            U.Email,
            L.ProductNo,
            P.ProductName,
            P.Price,
            P.FeeRate,
            L.PurchaseQuantity,
            L.Account,
            L.TotalFee,
            L.TotalAmount
    FROM dbo.LikeList AS L
    INNER JOIN dbo.Product AS P ON P.[No] = L.ProductNo
    INNER JOIN dbo.[User]  AS U ON U.UserID = L.UserID
    WHERE L.SN = @SN;
END
GO

-- 新增產品，並回傳產品流水號
CREATE OR ALTER PROCEDURE dbo.usp_Product_Insert
    @ProductName    NVARCHAR(100),
    @Price          DECIMAL(18, 2),
    @FeeRate        DECIMAL(6, 4),
    @ProductNo      INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;  -- 發生錯誤時整個交易都會失敗

    INSERT INTO dbo.Product (ProductName, Price, FeeRate)
    VALUES (@ProductName, @Price, @FeeRate);

    SET @ProductNo = CAST(SCOPE_IDENTITY() AS INT);
END
GO

-- 修改產品
CREATE OR ALTER PROCEDURE dbo.usp_Product_Update
    @ProductNo      INT,
    @ProductName    NVARCHAR(100),
    @Price          DECIMAL(18, 2),
    @FeeRate        DECIMAL(6, 4)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE dbo.Product
    SET ProductName = @ProductName,
        Price       = @Price,
        FeeRate     = @FeeRate
    WHERE [No] = @ProductNo;
END
GO

-- 刪除產品，要先刪除它的喜好紀錄
CREATE OR ALTER PROCEDURE dbo.usp_Product_Delete
    @ProductNo INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DELETE FROM dbo.Product
    WHERE [No] = @ProductNo;
END
GO

-- 新增喜好紀錄，並回傳流水序號
CREATE OR ALTER PROCEDURE dbo.usp_LikeList_Insert
    @UserID             VARCHAR(20),
    @ProductNo          INT,
    @PurchaseQuantity   INT,
    @Account            VARCHAR(20),
    @TotalFee           DECIMAL(18, 0),
    @TotalAmount        DECIMAL(18, 0),
    @SN                 INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO dbo.LikeList (UserID, ProductNo, PurchaseQuantity, Account, TotalFee, TotalAmount)
    VALUES (@UserID, @ProductNo, @PurchaseQuantity, @Account, @TotalFee, @TotalAmount);

    SET @SN = CAST(SCOPE_IDENTITY() AS INT);
END
GO

-- 修改喜好紀錄
CREATE OR ALTER PROCEDURE dbo.usp_LikeList_Update
    @SN                 INT,
    @PurchaseQuantity   INT,
    @Account            VARCHAR(20),
    @TotalFee           DECIMAL(18, 0),
    @TotalAmount        DECIMAL(18, 0)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE dbo.LikeList
    SET PurchaseQuantity    = @PurchaseQuantity,
        Account             = @Account,
        TotalFee            = @TotalFee,
        TotalAmount         = @TotalAmount,
        UpdateTime          = SYSDATETIME()
    WHERE SN = @SN;
END
GO

-- 刪除喜好紀錄
CREATE OR ALTER PROCEDURE dbo.usp_LikeList_Delete
    @SN INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DELETE FROM dbo.LikeList
    WHERE SN = @SN;
END
GO

SET NOEXEC OFF;
GO
