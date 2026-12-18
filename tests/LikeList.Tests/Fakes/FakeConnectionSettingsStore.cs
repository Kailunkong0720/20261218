using LikeList.Common.Models;
using LikeList.Repository.Interfaces;

namespace LikeList.Tests.Fakes;

/// <summary>
/// 假的連線設定，資料放在記憶體，不讀寫檔案。
/// 建立時有給連線字串代表已經設定，沒給代表還沒設定。
/// </summary>
public class FakeConnectionSettingsStore : IConnectionSettingsStore
{
    public FakeConnectionSettingsStore(string? connectionString = null)
    {
        ConnectionString = connectionString;
    }

    public string? ConnectionString { get; private set; }

    public string? Server { get; private set; }

    public string? DatabaseName { get; private set; }

    /// <summary>Save 被呼叫的次數</summary>
    public int SaveCount { get; private set; }

    public string? GetConnectionString() => ConnectionString;

    public DatabaseStatus GetStatus() => new()
    {
        IsConfigured = ConnectionString != null,
        Server = Server,
        DatabaseName = DatabaseName
    };

    public void Save(string server, string databaseName, string connectionString)
    {
        Server = server;
        DatabaseName = databaseName;
        ConnectionString = connectionString;
        SaveCount++;
    }
}
