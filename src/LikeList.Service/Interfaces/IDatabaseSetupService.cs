using LikeList.Common;
using LikeList.Common.Models;

namespace LikeList.Service.Interfaces;

/// <summary>
/// 資料庫設定。使用者輸入 SQL Server 位置和帳號密碼後，
/// 自動建立資料庫、資料表、Stored Procedure 和範例資料，並保存連線設定。
/// </summary>
public interface IDatabaseSetupService
{
    /// <summary>取得目前的設定狀態，包含伺服器和資料庫名稱</summary>
    DatabaseStatus GetStatus();

    /// <summary>
    /// 執行資料庫設定。
    /// 輸入錯誤或連不上資料庫時回傳 Invalid，已經設定過時回傳 Conflict。
    /// </summary>
    Task<ServiceResult<DatabaseSetupResult>> SetupAsync(DatabaseSetupRequest request);
}
