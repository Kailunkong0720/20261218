namespace LikeList.Tests.Integration;

/// <summary>
/// 需要資料庫的測試，有設定環境變數 LIKELIST_TEST_DB（連線字串）才會執行。
/// </summary>
public sealed class DatabaseFactAttribute : FactAttribute
{
    public const string ConnectionStringVariable = "LIKELIST_TEST_DB";

    public static string? ConnectionString => Environment.GetEnvironmentVariable(ConnectionStringVariable);

    public DatabaseFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            Skip = $"未設定環境變數 {ConnectionStringVariable}，略過資料庫整合測試。";
        }
    }
}
