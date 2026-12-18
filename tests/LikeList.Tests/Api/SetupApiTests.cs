using System.Net;
using System.Net.Http.Json;
using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Repository;
using LikeList.Repository.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LikeList.Tests.Api;

/// <summary>
/// 測試資料庫設定的 API，以及還沒設定時其他 API 的回應。
/// </summary>
public class SetupApiTests : IDisposable
{
    private readonly TestApiFactory _factory = new();
    private readonly HttpClient _client;

    public SetupApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static DatabaseSetupRequest CreateValidRequest() => new()
    {
        Server = "192.168.1.10",
        UserName = "sa",
        Password = "MySecret123",
        DatabaseName = "LikeListDB",
        CreateSampleData = true
    };

    [Fact]
    public async Task GetStatus_NotConfigured_ReturnsFalse()
    {
        var status = await _client.GetFromJsonAsync<DatabaseStatus>("api/setup");

        Assert.False(status!.IsConfigured);
    }

    [Fact]
    public async Task Post_Valid_Returns200_ThenStatusIsConfiguredWithoutPassword()
    {
        var response = await _client.PostAsJsonAsync("api/setup", CreateValidRequest());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<DatabaseSetupResult>();
        Assert.True(result!.DatabaseCreated);
        Assert.True(result.TablesCreated);
        Assert.True(result.SampleDataInserted);

        // 狀態只有伺服器和資料庫名稱，不能出現帳號密碼
        string statusJson = await _client.GetStringAsync("api/setup");
        var status = await _client.GetFromJsonAsync<DatabaseStatus>("api/setup");
        Assert.True(status!.IsConfigured);
        Assert.Equal("192.168.1.10", status.Server);
        Assert.Equal("LikeListDB", status.DatabaseName);
        Assert.DoesNotContain("MySecret123", statusJson);
    }

    [Fact]
    public async Task Post_AlreadyConfigured_Returns409()
    {
        await _client.PostAsJsonAsync("api/setup", CreateValidRequest());

        var response = await _client.PostAsJsonAsync("api/setup", CreateValidRequest());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidDatabaseName_Returns400WithDetail()
    {
        var request = CreateValidRequest();
        request.DatabaseName = "x;DROP DATABASE LikeListDB";

        var response = await _client.PostAsJsonAsync("api/setup", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.StartsWith("資料庫名稱需以英文字母開頭", problem!.Detail);
    }

    [Fact]
    public async Task Post_DatabaseError_Returns400WithFriendlyMessage()
    {
        _factory.DatabaseInitializer.FailWithMessage = "登入失敗，請確認帳號與密碼是否正確。";

        var response = await _client.PostAsJsonAsync("api/setup", CreateValidRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("登入失敗，請確認帳號與密碼是否正確。", problem!.Detail);
    }

    [Fact]
    public async Task DataApi_WhenNotConfigured_Returns503WithProblemType()
    {
        // 這裡用真正的 UserRepository，還沒設定時取得連線會丟出 DatabaseNotConfiguredException
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<IUserRepository, UserRepository>()));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("api/users");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(ApiProblemTypes.DatabaseNotConfigured, problem!.Type);
    }
}
