using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LikeList.Web.Filters;

/// <summary>
/// 連不上 Application Server 時（沒有啟動或網路中斷）顯示提示頁。
/// </summary>
public class ApiUnavailableExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        // StatusCode 是 null 代表沒有收到回應，也就是連線失敗。
        // 有狀態碼的錯誤（例如 500）不在這裡處理
        if (context.Exception is HttpRequestException { StatusCode: null })
        {
            context.Result = new ViewResult
            {
                ViewName = "ApiUnavailable",
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
            context.ExceptionHandled = true;
        }
    }
}
