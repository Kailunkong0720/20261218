using LikeList.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LikeList.Web.Filters;

/// <summary>
/// 還沒設定資料庫時導向設定頁，所以第一次打開網站會先看到設定頁。
/// </summary>
public class DatabaseNotConfiguredRedirectFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is DatabaseNotConfiguredException)
        {
            context.Result = new RedirectToActionResult("Index", "Setup", null);
            context.ExceptionHandled = true;
        }
    }
}
