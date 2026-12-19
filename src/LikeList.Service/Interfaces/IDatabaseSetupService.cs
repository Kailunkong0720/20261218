using LikeList.Common;
using LikeList.Common.Models;

namespace LikeList.Service.Interfaces;

/// <summary>
/// 資料庫設定的業務邏輯。
/// </summary>
public interface IDatabaseSetupService
{
    /// <summary>取得目前的設定</summary>
    DatabaseStatus GetStatus();

    /// <summary>執行設定，輸入錯誤或連不上回傳 Invalid，已經設定過回傳 Conflict</summary>
    Task<ServiceResult<DatabaseSetupResult>> SetupAsync(DatabaseSetupRequest request);
}
