using LikeList.Common.Models;

namespace LikeList.Web.Models;

/// <summary>
/// 喜好清單頁的資料，包含使用者資料和喜好清單。
/// </summary>
public class LikeListIndexViewModel
{
    /// <summary>使用者資料，資料庫沒有使用者時是 null</summary>
    public User? CurrentUser { get; init; }

    public IReadOnlyList<LikeItem> Items { get; init; } = [];

    /// <summary>總手續費的合計</summary>
    public decimal SumTotalFee => Items.Sum(item => item.TotalFee);

    /// <summary>預計扣款總金額的合計</summary>
    public decimal SumTotalAmount => Items.Sum(item => item.TotalAmount);
}
