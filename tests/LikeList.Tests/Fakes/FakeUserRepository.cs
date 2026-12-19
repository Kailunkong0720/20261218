using LikeList.Common.Models;
using LikeList.Repository.Interfaces;

namespace LikeList.Tests.Fakes;

/// <summary>
/// 假的使用者資料，只有一位。
/// </summary>
public class FakeUserRepository : IUserRepository
{
    private readonly List<User> _users =
    [
        new User { UserId = "A1236456789", UserName = "王o明", Email = "test@email.com", Account = "1111999666" }
    ];

    public Task<IReadOnlyList<User>> GetAllAsync() => Task.FromResult<IReadOnlyList<User>>(_users);

    public Task<User?> GetByIdAsync(string userId) => Task.FromResult(_users.FirstOrDefault(u => u.UserId == userId));
}
