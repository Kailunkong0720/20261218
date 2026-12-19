namespace LikeList.Common.Models;

/// <summary>
/// 新增和修改喜好商品時送給 API 的資料，手續費和總金額由 API 計算。
/// </summary>
public class LikeItemRequest
{
    /// <summary>使用者 ID，修改時不會用到</summary>
    public string UserId { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal Price { get; set; }

    /// <summary>手續費率，0.01 代表 1%</summary>
    public decimal FeeRate { get; set; }

    public int PurchaseQuantity { get; set; }

    /// <summary>預計扣款帳號</summary>
    public string Account { get; set; } = string.Empty;

    public LikeItem ToLikeItem(int sn = 0)
    {
        return new LikeItem
        {
            SN = sn,
            UserId = UserId,
            ProductName = ProductName,
            Price = Price,
            FeeRate = FeeRate,
            PurchaseQuantity = PurchaseQuantity,
            Account = Account
        };
    }
}
