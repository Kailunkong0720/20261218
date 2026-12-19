namespace LikeList.Repository;

/// <summary>
/// 資料庫設定失敗，Message 是中文，會直接顯示在畫面上。
/// </summary>
public class DatabaseSetupException : Exception
{
    public DatabaseSetupException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
