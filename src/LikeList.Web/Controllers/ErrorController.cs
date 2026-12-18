using System.Diagnostics;
using LikeList.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Web.Controllers;

/// <summary>
/// 正式環境發生沒有處理到的例外時，顯示一般的錯誤頁，不顯示例外的細節。
/// </summary>
public class ErrorController : Controller
{
    [Route("Error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index()
    {
        var model = new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        };

        return View("Error", model);
    }
}
