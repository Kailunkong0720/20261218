using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Repository;
using LikeList.Service;
using LikeList.Tests.Fakes;
using Microsoft.Data.SqlClient;

namespace LikeList.Tests.Integration;

/// <summary>
/// 在真正的 SQL Server 上測試資料庫設定，用臨時的資料庫，測完就刪除。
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
            // 第一次設定，全部都要建立
            var settings = new FakeConnectionSettingsStore();
            var first = await new DatabaseSetupService(new DatabaseInitializer(), settings).SetupAsync(request);

            Assert.True(first.IsSuccess, first.ErrorMessage);
            Assert.True(first.Data!.DatabaseCreated);
            Assert.True(first.Data.TablesCreated);
            Assert.True(first.Data.SampleDataInserted);

            // 用資料層讀讀看，確認 SP 和範例資料正確
            var connectionFactory = new SqlConnectionFactory(settings);
            Assert.Single(await new UserRepository(connectionFactory).GetAllAsync());

            var likes = await new LikeListRepository(connectionFactory).GetByUserAsync("A1236456789");
            Assert.Equal(2, likes.Count);
            Assert.Equal(45700m, likes.Sum(item => item.TotalAmount));

            // 第二次設定同一個資料庫，要沿用原本的資料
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
        // 用不存在的帳號，才不會把 sa 鎖住
        var request = CreateRequest("LikeListDB");
        request.UseWindowsAuthentication = false;
        request.UserName = "likelist_no_such_login";
        request.Password = "wrong-password";

        var result = await new DatabaseSetupService(new DatabaseInitializer(), new FakeConnectionSettingsStore()).SetupAsync(request);

        Assert.Equal(ServiceErrorType.Invalid, result.ErrorType);
        Assert.StartsWith("登入失敗", result.ErrorMessage);
    }

    /// <summary>伺服器和登入方式跟 LIKELIST_TEST_DB 一樣</summary>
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

    private static async Task DropDatabaseAsync(string databaseName)
    {
        // 還有連線時不能刪除，所以先清掉連線集區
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
