namespace LikeList.Common.Models;

/// <summary>
/// 使用者，對應 User 資料表。
/// </summary>
public class User
{
    /// <summary>使用者 ID</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>使用者名稱</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>聯絡電子信箱</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>預設扣款帳號</summary>
    public string Account { get; set; } = string.Empty;
}
