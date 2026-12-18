namespace LikeList.Common.Models;

/// <summary>
/// 目前的資料庫設定狀態，會顯示在畫面上，所以不包含帳號密碼。
/// </summary>
public class DatabaseStatus
{
    /// <summary>是否已經設定資料庫</summary>
    public bool IsConfigured { get; set; }

    /// <summary>SQL Server 位置，還沒設定時是 null</summary>
    public string? Server { get; set; }

    /// <summary>資料庫名稱，還沒設定時是 null</summary>
    public string? DatabaseName { get; set; }
}
