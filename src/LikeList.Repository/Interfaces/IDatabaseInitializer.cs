namespace LikeList.Repository.Interfaces;

/// <summary>
/// 建立資料庫、資料表、Stored Procedure 和範例資料，「資料庫設定」功能會用到。
///
/// 其他的資料存取都透過 Stored Procedure，但這時候資料庫或 SP 可能還不存在，
/// 所以直接執行 DB 資料夾的腳本，和幾個查詢系統資訊的 SQL。輸入的值都用參數傳入。
///
/// 失敗時丟出 <see cref="DatabaseSetupException"/>，訊息已經轉成中文。
/// </summary>
public interface IDatabaseInitializer
{
    /// <summary>
    /// 檢查資料庫是否存在。要先登入 SQL Server 才能查詢，所以也會確認位置和帳號密碼是否正確。
    /// </summary>
    /// <param name="serverConnectionString">連到 master 的連線字串</param>
    Task<bool> DatabaseExistsAsync(string serverConnectionString, string databaseName);

    /// <summary>建立資料庫</summary>
    /// <param name="serverConnectionString">連到 master 的連線字串</param>
    Task CreateDatabaseAsync(string serverConnectionString, string databaseName);

    /// <summary>
    /// 建立資料表（01_DDL.sql，已經存在的會略過）和 Stored Procedure（02_StoredProcedures.sql，每次都更新）。
    /// </summary>
    /// <returns>true 代表資料表是這次建立的，false 代表原本就有</returns>
    Task<bool> CreateSchemaAsync(string databaseConnectionString);

    /// <summary>資料表中是不是已經有資料（使用者或產品）</summary>
    Task<bool> HasDataAsync(string databaseConnectionString);

    /// <summary>匯入範例資料（03_DML.sql）。腳本會先清空資料表，呼叫前要先確認沒有資料。</summary>
    Task InsertSampleDataAsync(string databaseConnectionString);
}
