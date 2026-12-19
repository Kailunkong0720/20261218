namespace LikeList.Common;

/// <summary>
/// 錯誤種類，API 會轉成 HTTP 狀態碼。
/// </summary>
public enum ServiceErrorType
{
    /// <summary>沒有錯誤</summary>
    None,

    /// <summary>輸入錯誤（400）</summary>
    Invalid,

    /// <summary>找不到資料（404）</summary>
    NotFound,

    /// <summary>已經設定過資料庫（409）</summary>
    Conflict
}

/// <summary>
/// 新增、修改、刪除的結果。輸入錯誤和找不到資料用這個回傳，不丟例外。
/// </summary>
public class ServiceResult
{
    public ServiceErrorType ErrorType { get; protected init; }

    public bool IsSuccess => ErrorType == ServiceErrorType.None;

    /// <summary>錯誤訊息，會顯示在畫面上</summary>
    public string ErrorMessage { get; protected init; } = string.Empty;

    public static ServiceResult Success() => new() { ErrorType = ServiceErrorType.None };

    public static ServiceResult Invalid(string message) => new() { ErrorType = ServiceErrorType.Invalid, ErrorMessage = message };

    public static ServiceResult NotFound(string message) => new() { ErrorType = ServiceErrorType.NotFound, ErrorMessage = message };

    public static ServiceResult Conflict(string message) => new() { ErrorType = ServiceErrorType.Conflict, ErrorMessage = message };
}

/// <summary>
/// 有回傳資料的 ServiceResult。
/// </summary>
public class ServiceResult<T> : ServiceResult
{
    /// <summary>失敗時是 null</summary>
    public T? Data { get; private init; }

    public static ServiceResult<T> Success(T data) => new() { ErrorType = ServiceErrorType.None, Data = data };

    public static new ServiceResult<T> Invalid(string message) => new() { ErrorType = ServiceErrorType.Invalid, ErrorMessage = message };

    public static new ServiceResult<T> Conflict(string message) => new() { ErrorType = ServiceErrorType.Conflict, ErrorMessage = message };
}
