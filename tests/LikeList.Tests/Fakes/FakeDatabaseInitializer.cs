using LikeList.Repository;
using LikeList.Repository.Interfaces;

namespace LikeList.Tests.Fakes;

/// <summary>
/// 假的 DatabaseInitializer，不會連到資料庫。
/// 可以設定資料庫、資料表和資料原本是否存在，並記錄執行了哪些動作。
/// </summary>
public class FakeDatabaseInitializer : IDatabaseInitializer
{
    public bool DatabaseExists { get; set; }

    public bool TablesExist { get; set; }

    public bool HasData { get; set; }

    /// <summary>有設定時，第一個動作就會丟出這個訊息的例外，用來模擬連不上或登入失敗</summary>
    public string? FailWithMessage { get; set; }

    /// <summary>依照順序記錄執行過的動作</summary>
    public List<string> Calls { get; } = [];

    /// <summary>最後一次檢查資料庫是否存在時使用的連線字串</summary>
    public string? LastServerConnectionString { get; private set; }

    public Task<bool> DatabaseExistsAsync(string serverConnectionString, string databaseName)
    {
        Record("DatabaseExists");
        LastServerConnectionString = serverConnectionString;
        return Task.FromResult(DatabaseExists);
    }

    public Task CreateDatabaseAsync(string serverConnectionString, string databaseName)
    {
        Record("CreateDatabase");
        DatabaseExists = true;
        return Task.CompletedTask;
    }

    public Task<bool> CreateSchemaAsync(string databaseConnectionString)
    {
        Record("CreateSchema");
        bool created = !TablesExist;
        TablesExist = true;
        return Task.FromResult(created);
    }

    public Task<bool> HasDataAsync(string databaseConnectionString)
    {
        Record("HasData");
        return Task.FromResult(HasData);
    }

    public Task InsertSampleDataAsync(string databaseConnectionString)
    {
        Record("InsertSampleData");
        HasData = true;
        return Task.CompletedTask;
    }

    private void Record(string call)
    {
        if (FailWithMessage != null)
        {
            throw new DatabaseSetupException(FailWithMessage, new Exception("模擬的資料庫錯誤"));
        }

        Calls.Add(call);
    }
}
