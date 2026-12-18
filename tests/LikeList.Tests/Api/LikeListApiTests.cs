using System.Net;
using System.Net.Http.Json;
using LikeList.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Tests.Api;

/// <summary>
/// 測試喜好清單 API 的狀態碼、回傳內容和錯誤格式。
/// </summary>
public class LikeListApiTests : IDisposable
{
    private readonly TestApiFactory _factory = new();
    private readonly HttpClient _client;

    public LikeListApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static LikeItemRequest CreateValidRequest() => new()
    {
        UserId = "A1236456789",
        ProductName = "全球科技股票基金",
        Price = 1000m,
        FeeRate = 0.015m,
        PurchaseQuantity = 10,
        Account = "1111999666"
    };

    /// <summary>先在假的資料層放一筆資料，回傳它的流水序號</summary>
    private int SeedItem()
    {
        return _factory.LikeListRepository.Seed(CreateValidRequest().ToLikeItem()).SN;
    }

    #region 查詢

    [Fact]
    public async Task GetUsers_Returns200WithUsers()
    {
        var users = await _client.GetFromJsonAsync<List<User>>("api/users");

        Assert.NotNull(users);
        Assert.Equal("A1236456789", Assert.Single(users).UserId);
    }

    [Fact]
    public async Task GetUser_NotFound_Returns404()
    {
        var response = await _client.GetAsync("api/users/NOT_EXIST");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetLikeList_WithoutUserId_Returns400()
    {
        var response = await _client.GetAsync("api/likelist");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetLikeItem_NotFound_Returns404WithProblemDetails()
    {
        var response = await _client.GetAsync("api/likelist/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.False(string.IsNullOrEmpty(problem?.Detail));
    }

    #endregion

    #region 新增

    [Fact]
    public async Task Post_Valid_Returns201WithLocationAndTotals()
    {
        var response = await _client.PostAsJsonAsync("api/likelist", CreateValidRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<LikeItem>();
        Assert.NotNull(created);
        Assert.Equal(150m, created.TotalFee);
        Assert.Equal(10150m, created.TotalAmount);
        Assert.EndsWith($"/api/likelist/{created.SN}", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Post_InvalidAccount_Returns400WithMessage()
    {
        var request = CreateValidRequest();
        request.Account = "abc";

        var response = await _client.PostAsJsonAsync("api/likelist", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("扣款帳號需為 10 到 16 位數字。", problem?.Detail);
        Assert.Empty(_factory.LikeListRepository.Items);
    }

    [Fact]
    public async Task Post_NullFields_Returns400()
    {
        // 直接呼叫 API 時，欄位可能是 null 或沒有給
        var response = await _client.PostAsJsonAsync("api/likelist", new { userId = (string?)null, productName = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    #endregion

    #region 修改 / 刪除

    [Fact]
    public async Task Put_Existing_Returns204AndRecalculates()
    {
        int sn = SeedItem();
        var request = CreateValidRequest();
        request.PurchaseQuantity = 20;

        var response = await _client.PutAsJsonAsync($"api/likelist/{sn}", request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(20300m, _factory.LikeListRepository.Items[sn].TotalAmount);
    }

    [Fact]
    public async Task Put_NotFound_Returns404()
    {
        var response = await _client.PutAsJsonAsync("api/likelist/999", CreateValidRequest());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Existing_Returns204AndRemoves()
    {
        int sn = SeedItem();

        var response = await _client.DeleteAsync($"api/likelist/{sn}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(_factory.LikeListRepository.Items);
    }

    [Fact]
    public async Task Delete_NotFound_Returns404()
    {
        var response = await _client.DeleteAsync("api/likelist/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion
}
