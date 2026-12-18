namespace LikeList.Common.Models;

/// <summary>
/// 「資料庫設定」頁面輸入的內容，由 Web Server 送給 Application Server。
/// </summary>
public class DatabaseSetupRequest
{
    /// <summary>
    /// SQL Server 位置，可以是 IP 或主機名稱，後面可以加執行個體或連接埠，
    /// 例如 192.168.1.10、.\SQLEXPRESS、192.168.1.10,1433
    /// </summary>
    public string Server { get; set; } = string.Empty;

    /// <summary>
    /// true 是 Windows 驗證，用執行 Application Server 的 Windows 帳號登入。
    /// false 是 SQL Server 驗證，要輸入帳號和密碼。
    /// </summary>
    public bool UseWindowsAuthentication { get; set; }

    /// <summary>SQL Server 的登入帳號，Windows 驗證不用填</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>SQL Server 的登入密碼，Windows 驗證不用填</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>資料庫名稱，不存在時會自動建立</summary>
    public string DatabaseName { get; set; } = string.Empty;

    /// <summary>資料表沒有資料時，要不要匯入範例資料</summary>
    public bool CreateSampleData { get; set; }
}
