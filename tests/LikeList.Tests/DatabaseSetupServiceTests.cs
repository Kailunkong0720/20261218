using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Service;
using LikeList.Tests.Fakes;
using Microsoft.Data.SqlClient;

namespace LikeList.Tests;

/// <summary>
/// 測試資料庫設定的規則，包含建立順序、保留原本的資料、只能設定一次和輸入檢查。
/// </summary>
public class DatabaseSetupServiceTests
{
    private readonly FakeDatabaseInitializer _initializer = new();
    private readonly FakeConnectionSettingsStore _settingsStore = new();
    private readonly DatabaseSetupService _service;

    public DatabaseSetupServiceTests()
    {
        _service = new DatabaseSetupService(_initializer, _settingsStore);
    }

    private static DatabaseSetupRequest CreateValidRequest() => new()
    {
        Server = "192.168.1.10",
        UseWindowsAuthentication = false,
        UserName = "sa",
        Password = "P@ss;word=1",
        DatabaseName = "LikeListDB",
        CreateSampleData = true
    };

    #region 設定流程

    [Fact]
    public async Task SetupAsync_NewDatabase_CreatesEverythingAndSavesSettings()
    {
        var result = await _service.SetupAsync(CreateValidRequest());

        Assert.True(result.IsSuccess);
        Assert.True(result.Data!.DatabaseCreated);
        Assert.True(result.Data.TablesCreated);
        Assert.True(result.Data.SampleDataInserted);
        Assert.Equal(["DatabaseExists", "CreateDatabase", "CreateSchema", "HasData", "InsertSampleData"], _initializer.Calls);

        // 檢查和建立資料庫時連到 master，保存的連線字串則是連到使用者的資料庫
        Assert.Equal("master", new SqlConnectionStringBuilder(_initializer.LastServerConnectionString).InitialCatalog);

        var saved = new SqlConnectionStringBuilder(_settingsStore.ConnectionString);
        Assert.Equal("192.168.1.10", saved.DataSource);
        Assert.Equal("LikeListDB", saved.InitialCatalog);
        Assert.Equal("sa", saved.UserID);
        Assert.Equal("P@ss;word=1", saved.Password);
        Assert.Equal("192.168.1.10", _settingsStore.Server);
        Assert.Equal("LikeListDB", _settingsStore.DatabaseName);
    }

    [Fact]
    public async Task SetupAsync_ExistingDatabaseWithData_KeepsDataAndSkipsSampleData()
    {
        _initializer.DatabaseExists = true;
        _initializer.TablesExist = true;
        _initializer.HasData = true;

        var result = await _service.SetupAsync(CreateValidRequest());

        Assert.True(result.IsSuccess);
        Assert.False(result.Data!.DatabaseCreated);
        Assert.False(result.Data.TablesCreated);
        Assert.False(result.Data.SampleDataInserted);
        Assert.DoesNotContain("CreateDatabase", _initializer.Calls);
        Assert.DoesNotContain("InsertSampleData", _initializer.Calls);
        Assert.Equal(1, _settingsStore.SaveCount);
    }

    [Fact]
    public async Task SetupAsync_WithoutSampleData_DoesNotInsertSampleData()
    {
        var request = CreateValidRequest();
        request.CreateSampleData = false;

        var result = await _service.SetupAsync(request);

        Assert.True(result.IsSuccess);
        Assert.False(result.Data!.SampleDataInserted);
        Assert.DoesNotContain("InsertSampleData", _initializer.Calls);
    }

    [Fact]
    public async Task SetupAsync_WindowsAuthentication_IgnoresUserNameAndPassword()
    {
        var request = CreateValidRequest();
        request.UseWindowsAuthentication = true;

        var result = await _service.SetupAsync(request);

        Assert.True(result.IsSuccess);
        var saved = new SqlConnectionStringBuilder(_settingsStore.ConnectionString);
        Assert.True(saved.IntegratedSecurity);
        Assert.Empty(saved.UserID);
        Assert.Empty(saved.Password);
    }

    [Fact]
    public async Task SetupAsync_TrimsServerAndDatabaseName()
    {
        var request = CreateValidRequest();
        request.Server = "  192.168.1.10  ";
        request.DatabaseName = " LikeListDB ";

        await _service.SetupAsync(request);

        Assert.Equal("192.168.1.10", _settingsStore.Server);
        Assert.Equal("LikeListDB", _settingsStore.DatabaseName);
    }

    [Fact]
    public async Task SetupAsync_DatabaseError_ReturnsMessageAndDoesNotSave()
    {
        _initializer.FailWithMessage = "登入失敗，請確認帳號與密碼是否正確。";

        var result = await _service.SetupAsync(CreateValidRequest());

        Assert.Equal(ServiceErrorType.Invalid, result.ErrorType);
        Assert.Equal("登入失敗，請確認帳號與密碼是否正確。", result.ErrorMessage);
        Assert.Equal(0, _settingsStore.SaveCount);
        Assert.False(_service.GetStatus().IsConfigured);
    }

    [Fact]
    public async Task SetupAsync_AlreadyConfigured_ReturnsConflictAndDoesNothing()
    {
        var configuredStore = new FakeConnectionSettingsStore("Server=old;Database=LikeListDB;Integrated Security=true");
        var service = new DatabaseSetupService(_initializer, configuredStore);

        var result = await service.SetupAsync(CreateValidRequest());

        Assert.Equal(ServiceErrorType.Conflict, result.ErrorType);
        Assert.Empty(_initializer.Calls);
        Assert.Equal(0, configuredStore.SaveCount);
    }

    #endregion

    #region 輸入驗證

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("my server")]           // 不能有空白
    [InlineData("server;Database=x")]   // 不能有分號
    [InlineData("<script>")]
    public async Task SetupAsync_InvalidServer_ReturnsInvalid(string server)
    {
        var request = CreateValidRequest();
        request.Server = server;

        var result = await _service.SetupAsync(request);

        Assert.Equal(ServiceErrorType.Invalid, result.ErrorType);
        Assert.Empty(_initializer.Calls);
    }

    [Theory]
    [InlineData(@".\SQLEXPRESS")]
    [InlineData("192.168.1.10,1433")]
    [InlineData(@"(localdb)\MSSQLLocalDB")]
    [InlineData("db-server.example.local")]
    public async Task SetupAsync_ValidServerFormats_Succeed(string server)
    {
        var request = CreateValidRequest();
        request.Server = server;

        var result = await _service.SetupAsync(request);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1LikeList")]                   // 不能用數字開頭
    [InlineData("Like-List")]                   // 不能有減號
    [InlineData("LikeList];DROP DATABASE x;--")]
    [InlineData("喜好清單")]
    [InlineData("master")]                      // 系統資料庫
    [InlineData("TEMPDB")]
    public async Task SetupAsync_InvalidDatabaseName_ReturnsInvalid(string databaseName)
    {
        var request = CreateValidRequest();
        request.DatabaseName = databaseName;

        var result = await _service.SetupAsync(request);

        Assert.Equal(ServiceErrorType.Invalid, result.ErrorType);
        Assert.Empty(_initializer.Calls);
    }

    [Fact]
    public async Task SetupAsync_SqlAuthenticationWithoutUserName_ReturnsInvalid()
    {
        var request = CreateValidRequest();
        request.UserName = " ";

        var result = await _service.SetupAsync(request);

        Assert.Equal("使用 SQL Server 驗證時，請輸入帳號。", result.ErrorMessage);
    }

    [Fact]
    public async Task SetupAsync_SqlAuthenticationWithoutPassword_ReturnsInvalid()
    {
        var request = CreateValidRequest();
        request.Password = "";

        var result = await _service.SetupAsync(request);

        Assert.Equal("使用 SQL Server 驗證時，請輸入密碼。", result.ErrorMessage);
    }

    #endregion
}
