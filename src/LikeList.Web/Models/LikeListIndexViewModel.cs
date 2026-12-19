using LikeList.Common.Models;

namespace LikeList.Web.Models;

/// <summary>
/// 喜好清單頁的資料。
/// </summary>
public class LikeListIndexViewModel
{
    /// <summary>資料庫沒有使用者時是 null</summary>
    public User? CurrentUser { get; init; }

    public IReadOnlyList<LikeItem> Items { get; init; } = [];

    public decimal SumTotalFee => Items.Sum(item => item.TotalFee);

    public decimal SumTotalAmount => Items.Sum(item => item.TotalAmount);
}
