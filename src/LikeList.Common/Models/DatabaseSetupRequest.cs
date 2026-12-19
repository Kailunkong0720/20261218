namespace LikeList.Common.Models;

/// <summary>
/// 資料庫設定頁送給 API 的資料。
/// </summary>
public class DatabaseSetupRequest
{
    /// <summary>SQL Server 位置，例如 192.168.1.10、.\SQLEXPRESS、192.168.1.10,1433</summary>
    public string Server { get; set; } = string.Empty;

    /// <summary>true 是 Windows 驗證，false 是 SQL Server 驗證（要填帳號密碼）</summary>
    public bool UseWindowsAuthentication { get; set; }

    /// <summary>登入帳號，Windows 驗證不用填</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>登入密碼，Windows 驗證不用填</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>資料庫名稱，不存在時會自動建立</summary>
    public string DatabaseName { get; set; } = string.Empty;

    /// <summary>要不要匯入範例資料</summary>
    public bool CreateSampleData { get; set; }
}
