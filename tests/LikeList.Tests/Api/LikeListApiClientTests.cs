using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Web.ApiClients;

namespace LikeList.Tests.Api;

/// <summary>
/// 用 Web Server 的 LikeListApiClient 實際呼叫 Application Server，
/// 確認兩邊的 JSON 欄位、狀態碼和錯誤訊息對得起來。
/// </summary>
public class LikeListApiClientTests : IDisposable
{
    private const string UserId = "A1236456789";

    private readonly TestApiFactory _factory = new();
    private readonly LikeListApiClient _apiClient;

    public LikeListApiClientTests()
    {
        _apiClient = new LikeListApiClient(_factory.CreateClient());
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private static LikeItemRequest CreateValidRequest() => new()
    {
        UserId = UserId,
        ProductName = "全球科技股票基金",
        Price = 1000m,
        FeeRate = 0.015m,
        PurchaseQuantity = 10,
        Account = "1111999666"
    };

    [Fact]
    public async Task GetUserAsync_NotFound_ReturnsNull()
    {
        Assert.Null(await _apiClient.GetUserAsync("NOT_EXIST"));
    }

    [Fact]
    public async Task AddAsync_ThenQuery_ReturnsItemWithTotals()
    {
        var result = await _apiClient.AddAsync(CreateValidRequest());

        Assert.True(result.IsSuccess);

        var item = Assert.Single(await _apiClient.GetLikeListAsync(UserId));
        Assert.Equal("全球科技股票基金", item.ProductName);
        Assert.Equal(150m, item.TotalFee);
        Assert.Equal(10150m, item.TotalAmount);
        Assert.NotNull(await _apiClient.GetLikeItemAsync(item.SN));
    }

    [Fact]
    public async Task AddAsync_Invalid_ReturnsInvalidWithApiMessage()
    {
        var request = CreateValidRequest();
        request.Price = 10.123m;

        var result = await _apiClient.AddAsync(request);

        Assert.Equal(ServiceErrorType.Invalid, result.ErrorType);
        Assert.Equal("產品價格最多到小數第 2 位。", result.ErrorMessage);
    }

    [Fact]
    public async Task UpdateAsync_NotFound_ReturnsNotFound()
    {
        var result = await _apiClient.UpdateAsync(999, CreateValidRequest());

        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task DeleteAsync_Existing_Removes()
    {
        await _apiClient.AddAsync(CreateValidRequest());
        int sn = Assert.Single(await _apiClient.GetLikeListAsync(UserId)).SN;

        var result = await _apiClient.DeleteAsync(sn);

        Assert.True(result.IsSuccess);
        Assert.Null(await _apiClient.GetLikeItemAsync(sn));
    }
}
