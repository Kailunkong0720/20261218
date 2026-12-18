using LikeList.Common.Models;

namespace LikeList.Repository.Interfaces;

/// <summary>
/// 保存資料庫連線設定的介面。
/// 連線資訊是使用者在「資料庫設定」頁面輸入的，不寫在 appsettings.json。
/// 實作放在 Application Server，加密後存成檔案。
/// </summary>
public interface IConnectionSettingsStore
{
    /// <summary>目前的連線字串，還沒設定時回傳 null</summary>
    string? GetConnectionString();

    /// <summary>目前的伺服器和資料庫名稱，用來顯示在畫面上，不包含帳號密碼</summary>
    DatabaseStatus GetStatus();

    /// <summary>保存新的連線設定，之後都會用這個連線字串存取資料</summary>
    void Save(string server, string databaseName, string connectionString);
}
