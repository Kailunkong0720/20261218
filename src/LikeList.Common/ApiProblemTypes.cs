namespace LikeList.Common;

/// <summary>
/// API 錯誤回應（ProblemDetails）自訂的 type。
/// 同樣是 503，Web Server 用 type 分辨是還沒設定資料庫，還是其他原因。
/// </summary>
public static class ApiProblemTypes
{
    public const string DatabaseNotConfigured = "urn:likelist:database-not-configured";
}
