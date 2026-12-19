using LikeList.Repository;
using LikeList.Repository.Interfaces;

namespace LikeList.Tests.Fakes;

/// <summary>
/// 假的 DatabaseInitializer，不連資料庫，只記錄執行了哪些動作。
/// </summary>
public class FakeDatabaseInitializer : IDatabaseInitializer
{
    public bool DatabaseExists { get; set; }

    public bool TablesExist { get; set; }

    public bool HasData { get; set; }

    /// <summary>有值時會丟例外，模擬連不上或登入失敗</summary>
    public string? FailWithMessage { get; set; }

    /// <summary>執行過的動作</summary>
    public List<string> Calls { get; } = [];

    /// <summary>檢查資料庫時用的連線字串</summary>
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
