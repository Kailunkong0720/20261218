using LikeList.Common.Models;

namespace LikeList.Repository.Interfaces;

/// <summary>
/// 喜好清單的資料存取。
/// 新增、修改、刪除都會動到 Product 和 LikeList，要放在同一個 Transaction。
/// </summary>
public interface ILikeListRepository
{
    /// <summary>取得某位使用者的喜好清單</summary>
    Task<IReadOnlyList<LikeItem>> GetByUserAsync(string userId);

    /// <summary>用流水序號取得單筆，找不到時回傳 null</summary>
    Task<LikeItem?> GetBySnAsync(int sn);

    /// <summary>新增產品和喜好紀錄，回傳新的流水序號</summary>
    Task<int> AddAsync(LikeItem item);

    /// <summary>修改產品和喜好紀錄，用 item.SN 和 item.ProductNo 找到資料</summary>
    Task UpdateAsync(LikeItem item);

    /// <summary>刪除喜好紀錄和它的產品</summary>
    Task DeleteAsync(int sn, int productNo);
}
