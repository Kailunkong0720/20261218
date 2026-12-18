using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Service;
using LikeList.Tests.Fakes;

namespace LikeList.Tests;

public class LikeListServiceTests
{
    private const string UserId = "A1236456789";

    private readonly FakeLikeListRepository _likeListRepository = new();
    private readonly LikeListService _service;

    public LikeListServiceTests()
    {
        _service = new LikeListService(_likeListRepository, new FakeUserRepository());
    }

    /// <summary>一筆正確的資料，各個測試再修改要測的欄位</summary>
    private static LikeItem CreateValidItem() => new()
    {
        UserId = UserId,
        ProductName = "全球科技股票基金",
        Price = 1000m,
        FeeRate = 0.015m,
        PurchaseQuantity = 10,
        Account = "1111999666"
    };

    #region 新增

    [Fact]
    public async Task AddAsync_ValidItem_SavesWithCalculatedTotals()
    {
        var item = CreateValidItem();

        var result = await _service.AddAsync(item);

        Assert.True(result.IsSuccess);
        var saved = Assert.Single(_likeListRepository.Items.Values);
        Assert.Equal(150m, saved.TotalFee);
        Assert.Equal(10150m, saved.TotalAmount);

        // 新的流水序號會寫回 item，API 會用到
        Assert.Equal(saved.SN, item.SN);
    }

    [Fact]
    public async Task AddAsync_IgnoresTotalsFromInput()
    {
        // 前端送來的金額就算被改過，也要用系統算的
        var item = CreateValidItem();
        item.TotalFee = 1;
        item.TotalAmount = 1;

        await _service.AddAsync(item);

        var saved = Assert.Single(_likeListRepository.Items.Values);
        Assert.Equal(10150m, saved.TotalAmount);
    }

    [Fact]
    public async Task AddAsync_TrimsProductNameAndAccount()
    {
        var item = CreateValidItem();
        item.ProductName = "  全球科技股票基金  ";
        item.Account = " 1111999666 ";

        await _service.AddAsync(item);

        var saved = Assert.Single(_likeListRepository.Items.Values);
        Assert.Equal("全球科技股票基金", saved.ProductName);
        Assert.Equal("1111999666", saved.Account);
    }

    [Fact]
    public async Task AddAsync_UnknownUser_Fails()
    {
        var item = CreateValidItem();
        item.UserId = "NOT_EXIST";

        var result = await _service.AddAsync(item);

        Assert.Equal(ServiceErrorType.Invalid, result.ErrorType);
        Assert.Empty(_likeListRepository.Items);
    }

    [Theory]
    [InlineData(0)]          // 價格要大於 0
    [InlineData(-1)]
    [InlineData(10.123)]     // 最多兩位小數
    public async Task AddAsync_InvalidPrice_Fails(double price)
    {
        var item = CreateValidItem();
        item.Price = (decimal)price;

        var result = await _service.AddAsync(item);

        Assert.False(result.IsSuccess);
        Assert.Empty(_likeListRepository.Items);
    }

    [Theory]
    [InlineData(-0.01)]      // 不能是負數
    [InlineData(1.5)]        // 不能超過 100%
    [InlineData(0.00015)]    // 最多四位小數
    public async Task AddAsync_InvalidFeeRate_Fails(double feeRate)
    {
        var item = CreateValidItem();
        item.FeeRate = (decimal)feeRate;

        var result = await _service.AddAsync(item);

        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000000)]
    public async Task AddAsync_InvalidQuantity_Fails(int quantity)
    {
        var item = CreateValidItem();
        item.PurchaseQuantity = quantity;

        var result = await _service.AddAsync(item);

        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]                  // 太短
    [InlineData("12345678901234567")]    // 太長（17 碼）
    [InlineData("1111-999-666")]         // 有數字以外的字元
    [InlineData("' OR 1=1 --")]
    public async Task AddAsync_InvalidAccount_Fails(string account)
    {
        var item = CreateValidItem();
        item.Account = account;

        var result = await _service.AddAsync(item);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task AddAsync_EmptyProductName_Fails()
    {
        var item = CreateValidItem();
        item.ProductName = "   ";

        var result = await _service.AddAsync(item);

        Assert.False(result.IsSuccess);
    }

    #endregion

    #region 修改

    [Fact]
    public async Task UpdateAsync_RecalculatesTotals()
    {
        var existing = _likeListRepository.Seed(CreateValidItem());

        var changed = CreateValidItem();
        changed.SN = existing.SN;
        changed.PurchaseQuantity = 20;

        var result = await _service.UpdateAsync(changed);

        Assert.True(result.IsSuccess);
        Assert.Equal(300m, _likeListRepository.Items[existing.SN].TotalFee);
        Assert.Equal(20300m, _likeListRepository.Items[existing.SN].TotalAmount);
    }

    [Fact]
    public async Task UpdateAsync_KeepsOriginalUserAndProductNo()
    {
        var existing = _likeListRepository.Seed(CreateValidItem());

        // 模擬表單的隱藏欄位被改過
        var changed = CreateValidItem();
        changed.SN = existing.SN;
        changed.UserId = "SOMEONE_ELSE";
        changed.ProductNo = 999;

        await _service.UpdateAsync(changed);

        var saved = _likeListRepository.Items[existing.SN];
        Assert.Equal(UserId, saved.UserId);
        Assert.Equal(existing.ProductNo, saved.ProductNo);
    }

    [Fact]
    public async Task UpdateAsync_NotFound_Fails()
    {
        var item = CreateValidItem();
        item.SN = 999;

        var result = await _service.UpdateAsync(item);

        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    #endregion

    #region 刪除

    [Fact]
    public async Task DeleteAsync_Existing_Removes()
    {
        var existing = _likeListRepository.Seed(CreateValidItem());

        var result = await _service.DeleteAsync(existing.SN);

        Assert.True(result.IsSuccess);
        Assert.Empty(_likeListRepository.Items);
    }

    [Fact]
    public async Task DeleteAsync_NotFound_Fails()
    {
        var result = await _service.DeleteAsync(999);

        Assert.Equal(ServiceErrorType.NotFound, result.ErrorType);
    }

    #endregion
}
