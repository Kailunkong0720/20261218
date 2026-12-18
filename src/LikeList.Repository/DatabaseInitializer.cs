using System.Data;
using LikeList.Repository.Interfaces;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 建立資料庫、資料表、Stored Procedure 和範例資料，說明見 <see cref="IDatabaseInitializer"/>。
/// </summary>
public class DatabaseInitializer : IDatabaseInitializer
{
    public Task<bool> DatabaseExistsAsync(string serverConnectionString, string databaseName)
    {
        return RunAsync(serverConnectionString, async connection =>
        {
            await using var command = new SqlCommand("SELECT DB_ID(@DatabaseName);", connection);
            command.Parameters.Add("@DatabaseName", SqlDbType.NVarChar, 128).Value = databaseName;

            // DB_ID 找不到資料庫時回傳 NULL
            return await command.ExecuteScalarAsync() is not DBNull;
        });
    }

    public Task CreateDatabaseAsync(string serverConnectionString, string databaseName)
    {
        return RunAsync(serverConnectionString, async connection =>
        {
            // CREATE DATABASE 的名稱不能用參數，所以先把名稱當成參數送到 SQL Server，
            // 再用 QUOTENAME 加上 [] 組成指令，防止 SQL Injection。
            // 業務層也有限制名稱只能是英文、數字和底線。
            const string sql = """
                DECLARE @sql NVARCHAR(300) = N'CREATE DATABASE ' + QUOTENAME(@DatabaseName) + N';';
                EXEC sys.sp_executesql @sql;
                """;

            await using var command = new SqlCommand(sql, connection)
            {
                CommandTimeout = SqlScript.CommandTimeoutSeconds
            };
            command.Parameters.Add("@DatabaseName", SqlDbType.NVarChar, 128).Value = databaseName;

            await command.ExecuteNonQueryAsync();
        });
    }

    public Task<bool> CreateSchemaAsync(string databaseConnectionString)
    {
        return RunAsync(databaseConnectionString, async connection =>
        {
            // LikeList 是最後建立的資料表，用它判斷資料表是不是原本就有
            const string sql = "SELECT CASE WHEN OBJECT_ID(N'dbo.LikeList', N'U') IS NULL THEN 0 ELSE 1 END;";
            await using var command = new SqlCommand(sql, connection);
            bool tablesExisted = (int)(await command.ExecuteScalarAsync())! == 1;

            await SqlScript.ExecuteAsync(connection, "01_DDL.sql");
            await SqlScript.ExecuteAsync(connection, "02_StoredProcedures.sql");

            return !tablesExisted;
        });
    }

    public Task<bool> HasDataAsync(string databaseConnectionString)
    {
        return RunAsync(databaseConnectionString, async connection =>
        {
            const string sql = """
                SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.[User])
                              OR EXISTS (SELECT 1 FROM dbo.Product)
                            THEN 1 ELSE 0 END;
                """;

            await using var command = new SqlCommand(sql, connection);
            return (int)(await command.ExecuteScalarAsync())! == 1;
        });
    }

    public Task InsertSampleDataAsync(string databaseConnectionString)
    {
        return RunAsync(databaseConnectionString, connection => SqlScript.ExecuteAsync(connection, "03_DML.sql"));
    }

    /// <summary>
    /// 開啟連線並執行指定的動作，把 SqlException 轉成中文訊息的 DatabaseSetupException。
    ///
    /// 設定時不使用連線集區（Pooling = false）。連線失敗後，集區會有一段時間
    /// 直接回傳同一個錯誤，使用者改好 SQL Server 的設定後馬上重試，還是會看到舊的錯誤。
    /// </summary>
    private static async Task<T> RunAsync<T>(string connectionString, Func<SqlConnection, Task<T>> action)
    {
        var builder = new SqlConnectionStringBuilder(connectionString) { Pooling = false };

        try
        {
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();
            return await action(connection);
        }
        catch (SqlException ex)
        {
            throw new DatabaseSetupException(ToFriendlyMessage(ex), ex);
        }
    }

    /// <summary>沒有回傳值的版本</summary>
    private static Task RunAsync(string connectionString, Func<SqlConnection, Task> action)
    {
        return RunAsync(connectionString, async connection =>
        {
            await action(connection);
            return true;
        });
    }

    /// <summary>把常見的 SQL Server 錯誤代碼轉成中文說明</summary>
    private static string ToFriendlyMessage(SqlException ex)
    {
        return ex.Number switch
        {
            // SQL Server 只允許 Windows 驗證時，用帳號密碼登入有時會收到 233，不是 18456
            18456 or 233 =>
                "登入失敗，請確認帳號與密碼是否正確，以及 SQL Server 是否已啟用「SQL Server 驗證」" +
                "（伺服器屬性 → 安全性 → SQL Server 及 Windows 驗證模式）。",
            18452 => "SQL Server 不接受這個 Windows 帳號登入，請改用 SQL Server 驗證。",
            4060 => "無法開啟資料庫，請確認這個帳號有存取該資料庫的權限。",
            262 => "這個帳號沒有建立資料庫的權限。請改用有權限的帳號，或請資料庫管理員先建立資料庫。",
            -2 => "連線逾時，請確認 SQL Server 位置是否正確、網路是否通暢。",

            // 找不到伺服器或連線被拒絕
            -1 or 2 or 26 or 40 or 53 or 258 or 10060 or 10061 or 11001 =>
                "無法連線到 SQL Server。請確認位置是否正確、SQL Server 已啟動，" +
                "並已開啟 TCP/IP 連線與防火牆的連接埠（預設 1433）。",

            _ => $"資料庫設定失敗（SQL Server 錯誤 {ex.Number}）：{ex.Message}"
        };
    }
}
