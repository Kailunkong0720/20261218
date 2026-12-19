using LikeList.Common.Models;

namespace LikeList.Repository.Interfaces;

/// <summary>
/// 保存資料庫的連線設定，實作在 LikeList.Api。
/// </summary>
public interface IConnectionSettingsStore
{
    /// <summary>目前的連線字串，還沒設定回傳 null</summary>
    string? GetConnectionString();

    /// <summary>目前的伺服器和資料庫名稱，不包含帳號密碼</summary>
    DatabaseStatus GetStatus();

    /// <summary>保存連線設定</summary>
    void Save(string server, string databaseName, string connectionString);
}
