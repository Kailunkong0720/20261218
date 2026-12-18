namespace LikeList.Repository;

/// <summary>
/// 資料庫設定失敗（連不上、登入失敗、沒有權限等）。
/// Message 已經是中文，業務層會直接回傳給畫面顯示。
/// </summary>
public class DatabaseSetupException : Exception
{
    public DatabaseSetupException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
