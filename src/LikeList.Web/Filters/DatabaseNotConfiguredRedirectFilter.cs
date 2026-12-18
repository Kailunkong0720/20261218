using LikeList.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LikeList.Web.Filters;

/// <summary>
/// Application Server 回報還沒設定資料庫時，把使用者導向資料庫設定頁。
/// 所以第一次打開網站就會進入設定頁。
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
