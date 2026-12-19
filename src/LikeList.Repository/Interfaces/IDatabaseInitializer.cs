namespace LikeList.Repository.Interfaces;

/// <summary>
/// 建立資料庫、資料表、Stored Procedure 和範例資料，失敗時丟出 DatabaseSetupException。
/// 這時候 Stored Procedure 還沒建立，所以直接執行 DB 資料夾的腳本。
/// </summary>
public interface IDatabaseInitializer
{
    /// <summary>檢查資料庫是否存在，serverConnectionString 要連到 master</summary>
    Task<bool> DatabaseExistsAsync(string serverConnectionString, string databaseName);

    /// <summary>建立資料庫，serverConnectionString 要連到 master</summary>
    Task CreateDatabaseAsync(string serverConnectionString, string databaseName);

    /// <summary>建立資料表和 Stored Procedure，資料表原本就有時回傳 false</summary>
    Task<bool> CreateSchemaAsync(string databaseConnectionString);

    /// <summary>資料表是不是已經有資料</summary>
    Task<bool> HasDataAsync(string databaseConnectionString);

    /// <summary>匯入範例資料，腳本會先清空資料表，呼叫前要確認沒有資料</summary>
    Task InsertSampleDataAsync(string databaseConnectionString);
}
