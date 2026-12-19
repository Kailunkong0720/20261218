using LikeList.Common.Models;

namespace LikeList.Repository.Interfaces;

/// <summary>
/// 喜好清單的資料存取。
/// </summary>
public interface ILikeListRepository
{
    /// <summary>取得某位使用者的喜好清單</summary>
    Task<IReadOnlyList<LikeItem>> GetByUserAsync(string userId);

    /// <summary>取得單筆，找不到回傳 null</summary>
    Task<LikeItem?> GetBySnAsync(int sn);

    /// <summary>新增產品和喜好紀錄，回傳新的流水序號</summary>
    Task<int> AddAsync(LikeItem item);

    /// <summary>修改產品和喜好紀錄</summary>
    Task UpdateAsync(LikeItem item);

    /// <summary>刪除喜好紀錄和它的產品</summary>
    Task DeleteAsync(int sn, int productNo);
}
