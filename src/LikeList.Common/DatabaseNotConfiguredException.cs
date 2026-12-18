namespace LikeList.Common;

/// <summary>
/// 還沒設定資料庫就要存取資料時丟出。
/// Application Server 會轉成 503，type 是 <see cref="ApiProblemTypes.DatabaseNotConfigured"/>。
/// Web Server 收到 503 後也會丟出這個例外，再由篩選器導向「資料庫設定」頁面。
/// </summary>
public class DatabaseNotConfiguredException : Exception
{
    public DatabaseNotConfiguredException()
        : base("尚未完成資料庫設定。")
    {
    }
}
