using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Repository;
using LikeList.Repository.Interfaces;
using LikeList.Web.ApiClients;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LikeList.Tests.Api;

/// <summary>
/// 用 Web Server 的 LikeListApiClient 實際呼叫資料庫設定的 API。
/// </summary>
public class SetupApiClientTests : IDisposable
{
    private readonly TestApiFactory _factory = new();
    private readonly LikeListApiClient _apiClient;

    public SetupApiClientTests()
    {
        _apiClient = new LikeListApiClient(_factory.CreateClient());
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private static DatabaseSetupRequest CreateValidRequest() => new()
    {
        Server = ".",
        UseWindowsAuthentication = true,
        DatabaseName = "LikeListDB",
        CreateSampleData = true
    };

    [Fact]
    public async Task SetupDatabaseAsync_Valid_ReturnsResultAndStatusBecomesConfigured()
    {
        Assert.False((await _apiClient.GetDatabaseStatusAsync()).IsConfigured);

        var result = await _apiClient.SetupDatabaseAsync(CreateValidRequest());

        Assert.True(result.IsSuccess);
        Assert.True(result.Data!.DatabaseCreated);

        var status = await _apiClient.GetDatabaseStatusAsync();
        Assert.True(status.IsConfigured);
        Assert.Equal("LikeListDB", status.DatabaseName);
    }

    [Fact]
    public async Task SetupDatabaseAsync_DatabaseError_ReturnsInvalidWithApiMessage()
    {
        _factory.DatabaseInitializer.FailWithMessage = "無法連線到 SQL Server。";

        var result = await _apiClient.SetupDatabaseAsync(CreateValidRequest());

        Assert.Equal(ServiceErrorType.Invalid, result.ErrorType);
        Assert.Equal("無法連線到 SQL Server。", result.ErrorMessage);
    }

    [Fact]
    public async Task SetupDatabaseAsync_AlreadyConfigured_ReturnsConflict()
    {
        await _apiClient.SetupDatabaseAsync(CreateValidRequest());

        var result = await _apiClient.SetupDatabaseAsync(CreateValidRequest());

        Assert.Equal(ServiceErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task GetUsersAsync_WhenNotConfigured_ThrowsDatabaseNotConfigured()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<IUserRepository, UserRepository>()));
        var apiClient = new LikeListApiClient(factory.CreateClient());

        await Assert.ThrowsAsync<DatabaseNotConfiguredException>(() => apiClient.GetUsersAsync());
    }
}
