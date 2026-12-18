using LikeList.Common.Models;
using LikeList.Repository.Interfaces;
using LikeList.Service.Interfaces;

namespace LikeList.Service;

/// <summary>
/// 使用者的業務邏輯，目前只有查詢，直接呼叫資料層。
/// </summary>
public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public Task<IReadOnlyList<User>> GetAllAsync() => _userRepository.GetAllAsync();

    public Task<User?> GetByIdAsync(string userId) => _userRepository.GetByIdAsync(userId);
}
