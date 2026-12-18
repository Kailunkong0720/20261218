namespace LikeList.Common;

/// <summary>
/// 錯誤的種類，API 會轉成對應的 HTTP 狀態碼。
/// </summary>
public enum ServiceErrorType
{
    /// <summary>成功，沒有錯誤</summary>
    None,

    /// <summary>輸入的資料不正確（HTTP 400）</summary>
    Invalid,

    /// <summary>找不到資料（HTTP 404）</summary>
    NotFound,

    /// <summary>目前狀態不允許這個操作，例如資料庫已經設定過（HTTP 409）</summary>
    Conflict
}

/// <summary>
/// 新增、修改、刪除的執行結果。
/// 輸入錯誤、找不到資料這類可以預期的錯誤用這個回傳，不丟例外。
/// 業務層和 Web 呼叫 API 的程式都回傳這個類別，畫面的處理方式就會一樣。
/// </summary>
public class ServiceResult
{
    public ServiceErrorType ErrorType { get; protected init; }

    public bool IsSuccess => ErrorType == ServiceErrorType.None;

    /// <summary>失敗的原因，可以直接顯示在畫面上</summary>
    public string ErrorMessage { get; protected init; } = string.Empty;

    public static ServiceResult Success() => new() { ErrorType = ServiceErrorType.None };

    public static ServiceResult Invalid(string message) => new() { ErrorType = ServiceErrorType.Invalid, ErrorMessage = message };

    public static ServiceResult NotFound(string message) => new() { ErrorType = ServiceErrorType.NotFound, ErrorMessage = message };

    public static ServiceResult Conflict(string message) => new() { ErrorType = ServiceErrorType.Conflict, ErrorMessage = message };
}

/// <summary>
/// 可以帶回資料的執行結果，例如資料庫設定完成後，回傳建立了哪些東西。
/// </summary>
public class ServiceResult<T> : ServiceResult
{
    /// <summary>成功時帶回的資料，失敗時是 null</summary>
    public T? Data { get; private init; }

    public static ServiceResult<T> Success(T data) => new() { ErrorType = ServiceErrorType.None, Data = data };

    public static new ServiceResult<T> Invalid(string message) => new() { ErrorType = ServiceErrorType.Invalid, ErrorMessage = message };

    public static new ServiceResult<T> Conflict(string message) => new() { ErrorType = ServiceErrorType.Conflict, ErrorMessage = message };
}
