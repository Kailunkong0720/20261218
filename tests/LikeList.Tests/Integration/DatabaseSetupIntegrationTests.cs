using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Repository;
using LikeList.Service;
using LikeList.Tests.Fakes;
using Microsoft.Data.SqlClient;

namespace LikeList.Tests.Integration;

/// <summary>
/// 在真正的 SQL Server 上執行資料庫設定。
/// 用 LIKELIST_TEST_DB 的伺服器和登入方式，另外建立一個臨時資料庫，測試完就刪除，
/// 不會動到 LikeListDB。
/// 主要是確認用程式執行 DB 資料夾的腳本，結果和用 sqlcmd 執行相同。
/// </summary>
public class DatabaseSetupIntegrationTests
{
    [DatabaseFact]
    public async Task SetupAsync_NewDatabase_CreatesSchemaAndSampleData_SecondRunKeepsData()
    {
        string databaseName = "LikeListTest_" + Guid.NewGuid().ToString("N")[..8];
        var request = CreateRequest(databaseName);

        try
        {
            // 第一次設定，會建立資料庫、資料表、SP 和範例資料
            var settings = new FakeConnectionSettingsStore();
            var first = await new DatabaseSetupService(new DatabaseInitializer(), settings).SetupAsync(request);

            Assert.True(first.IsSuccess, first.ErrorMessage);
            Assert.True(first.Data!.DatabaseCreated);
            Assert.True(first.Data.TablesCreated);
            Assert.True(first.Data.SampleDataInserted);

            // 用真正的資料層讀取，確認 SP 和範例資料都正確
            var connectionFactory = new SqlConnectionFactory(settings);
            Assert.Single(await new UserRepository(connectionFactory).GetAllAsync());

            var likes = await new LikeListRepository(connectionFactory).GetByUserAsync("A1236456789");
            Assert.Equal(2, likes.Count);
            Assert.Equal(45700m, likes.Sum(item => item.TotalAmount));

            // 第二次設定同一個資料庫，會沿用原本的資料，不會重建也不會重複匯入
            var second = await new DatabaseSetupService(new DatabaseInitializer(), new FakeConnectionSettingsStore())
                .SetupAsync(CreateRequest(databaseName));

            Assert.True(second.IsSuccess, second.ErrorMessage);
            Assert.False(second.Data!.DatabaseCreated);
            Assert.False(second.Data.TablesCreated);
            Assert.False(second.Data.SampleDataInserted);
            Assert.Single(await new UserRepository(connectionFactory).GetAllAsync());
        }
        finally
        {
            await DropDatabaseAsync(databaseName);
        }
    }

    [DatabaseFact]
    public async Task SetupAsync_WrongLogin_ReturnsFriendlyMessage()
    {
        // 用不存在的帳號測試，才不會讓真正的帳號（例如 sa）被鎖定
        var request = CreateRequest("LikeListDB");
        request.UseWindowsAuthentication = false;
        request.UserName = "likelist_no_such_login";
        request.Password = "wrong-password";

        var result = await new DatabaseSetupService(new DatabaseInitializer(), new FakeConnectionSettingsStore()).SetupAsync(request);

        Assert.Equal(ServiceErrorType.Invalid, result.ErrorType);
        Assert.StartsWith("登入失敗", result.ErrorMessage);
    }

    /// <summary>用 LIKELIST_TEST_DB 的伺服器和登入方式</summary>
    private static DatabaseSetupRequest CreateRequest(string databaseName)
    {
        var testDb = new SqlConnectionStringBuilder(DatabaseFactAttribute.ConnectionString);

        return new DatabaseSetupRequest
        {
            Server = testDb.DataSource,
            UseWindowsAuthentication = testDb.IntegratedSecurity,
            UserName = testDb.UserID,
            Password = testDb.Password,
            DatabaseName = databaseName,
            CreateSampleData = true
        };
    }

    /// <summary>測試完刪除臨時資料庫</summary>
    private static async Task DropDatabaseAsync(string databaseName)
    {
        // 先清掉連線集區，不然還有連線時無法刪除資料庫
        SqlConnection.ClearAllPools();

        var master = new SqlConnectionStringBuilder(DatabaseFactAttribute.ConnectionString) { InitialCatalog = "master" };
        const string sql = """
            IF DB_ID(@Name) IS NOT NULL
            BEGIN
                DECLARE @sql NVARCHAR(400) =
                    N'ALTER DATABASE ' + QUOTENAME(@Name) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; ' +
                    N'DROP DATABASE ' + QUOTENAME(@Name) + N';';
                EXEC sys.sp_executesql @sql;
            END
            """;

        await using var connection = new SqlConnection(master.ConnectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Name", databaseName);

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}
