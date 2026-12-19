using LikeList.Common.Models;

namespace LikeList.Repository.Interfaces;

/// <summary>
/// 使用者的資料存取。
/// </summary>
public interface IUserRepository
{
    /// <summary>取得所有使用者</summary>
    Task<IReadOnlyList<User>> GetAllAsync();

    /// <summary>取得一位使用者，找不到回傳 null</summary>
    Task<User?> GetByIdAsync(string userId);
}
