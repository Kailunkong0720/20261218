namespace LikeList.Common;

/// <summary>
/// 還沒設定資料庫就存取資料時丟出，最後會導向資料庫設定頁。
/// </summary>
public class DatabaseNotConfiguredException : Exception
{
    public DatabaseNotConfiguredException()
        : base("尚未完成資料庫設定。")
    {
    }
}
