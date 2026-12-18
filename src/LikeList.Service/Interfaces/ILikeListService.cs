using LikeList.Common;
using LikeList.Common.Models;

namespace LikeList.Service.Interfaces;

/// <summary>
/// 喜好清單的業務邏輯，檢查輸入和計算金額後，再交給資料層。
/// </summary>
public interface ILikeListService
{
    /// <summary>查詢某位使用者的喜好清單</summary>
    Task<IReadOnlyList<LikeItem>> GetByUserAsync(string userId);

    /// <summary>用流水序號取得單筆，找不到時回傳 null</summary>
    Task<LikeItem?> GetBySnAsync(int sn);

    /// <summary>新增喜好商品，金額由系統計算</summary>
    Task<ServiceResult> AddAsync(LikeItem item);

    /// <summary>修改喜好商品，金額會重新計算</summary>
    Task<ServiceResult> UpdateAsync(LikeItem item);

    /// <summary>刪除喜好商品和它的產品資料</summary>
    Task<ServiceResult> DeleteAsync(int sn);
}
