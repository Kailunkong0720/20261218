namespace LikeList.Common;

/// <summary>
/// API 回傳錯誤時自訂的 type，網站用來判斷是不是還沒設定資料庫。
/// </summary>
public static class ApiProblemTypes
{
    public const string DatabaseNotConfigured = "urn:likelist:database-not-configured";
}
