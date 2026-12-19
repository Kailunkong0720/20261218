using System.Diagnostics;
using LikeList.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Web.Controllers;

/// <summary>
/// 正式環境的錯誤頁，不顯示例外的內容。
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
