using LikeList.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LikeList.Api.Filters;

/// <summary>
/// 還沒設定資料庫時，需要用到資料庫的 API 會回傳 503，原因寫在 ProblemDetails 的 type。
/// Web Server 收到後會把使用者導向「資料庫設定」頁面。
/// </summary>
public class DatabaseNotConfiguredExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not DatabaseNotConfiguredException)
        {
            return;
        }

        var problem = new ProblemDetails
        {
            Type = ApiProblemTypes.DatabaseNotConfigured,
            Title = "尚未完成資料庫設定",
            Status = StatusCodes.Status503ServiceUnavailable,
            Detail = "請先在網站的「資料庫設定」頁面設定 SQL Server 連線。"
        };

        context.Result = new ObjectResult(problem) { StatusCode = problem.Status };
        context.ExceptionHandled = true;
    }
}
