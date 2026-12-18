namespace LikeList.Common;

/// <summary>
/// 欄位的驗證規則，畫面和業務層都用這一份，才不會兩邊不一樣。
/// 長度和小數位數要和資料表的欄位相同。
/// </summary>
public static class ValidationRules
{
    // 產品名稱：NVARCHAR(100)
    public const int ProductNameMaxLength = 100;

    // 產品價格：DECIMAL(18, 2)
    public const double PriceMin = 0.01;
    public const double PriceMax = 99999999.99;
    public const int PriceDecimalPlaces = 2;

    // 手續費率：DECIMAL(6, 4)，0 ~ 1（0% ~ 100%）
    public const double FeeRateMin = 0;
    public const double FeeRateMax = 1;
    public const int FeeRateDecimalPlaces = 4;

    // 購買數量
    public const int QuantityMin = 1;
    public const int QuantityMax = 999999;

    // 扣款帳號：10 到 16 位數字
    public const string AccountPattern = @"^\d{10,16}$";

    // ---------- 資料庫設定 ----------

    // SQL Server 位置，可以是 IP 或主機名稱，後面可以加「\執行個體」或「,連接埠」，
    // 例如 192.168.1.10、.\SQLEXPRESS、192.168.1.10,1433、(localdb)\MSSQLLocalDB
    public const string ServerPattern = @"^[A-Za-z0-9.\-_\\,:()]+$";
    public const int ServerMaxLength = 128;

    // 資料庫名稱：英文字母開頭，只能有英文、數字和底線。
    // 名稱會用在 CREATE DATABASE，不能用參數傳入，所以不允許特殊字元
    public const string DatabaseNamePattern = "^[A-Za-z][A-Za-z0-9_]*$";
    public const int DatabaseNameMaxLength = 100;

    // SQL Server 帳號和密碼的長度上限，SQL Server 的限制都是 128
    public const int SqlLoginMaxLength = 128;
}
