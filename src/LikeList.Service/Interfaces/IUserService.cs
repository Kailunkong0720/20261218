using LikeList.Common.Models;

namespace LikeList.Service.Interfaces;

/// <summary>
/// 使用者的業務邏輯。
/// </summary>
public interface IUserService
{
    /// <summary>取得所有使用者</summary>
    Task<IReadOnlyList<User>> GetAllAsync();

    /// <summary>用 ID 取得使用者，找不到時回傳 null</summary>
    Task<User?> GetByIdAsync(string userId);
}
