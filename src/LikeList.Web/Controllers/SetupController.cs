using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Web.ApiClients;
using LikeList.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Web.Controllers;

/// <summary>
/// 資料庫設定頁，設定完成後只顯示目前的設定，不能再改。
/// </summary>
public class SetupController : Controller
{
    private readonly LikeListApiClient _api;

    public SetupController(LikeListApiClient api)
    {
        _api = api;
    }

    // GET: /Setup
    public async Task<IActionResult> Index()
    {
        var status = await _api.GetDatabaseStatusAsync();
        if (status.IsConfigured)
        {
            return View("Configured", status);
        }

        return View(new DatabaseSetupViewModel());
    }

    // POST: /Setup
    [HttpPost]
    public async Task<IActionResult> Index(DatabaseSetupViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _api.SetupDatabaseAsync(model.ToRequest());

        // 已經設定過了，回設定頁顯示目前的設定
        if (result.ErrorType == ServiceErrorType.Conflict)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        // 連不上或登入失敗，留在表單顯示原因
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
            return View(model);
        }

        TempData["SuccessMessage"] = BuildSuccessMessage(model.DatabaseName!, result.Data!);
        return RedirectToAction("Index", "LikeList");
    }

    /// <summary>組出設定完成的訊息</summary>
    private static string BuildSuccessMessage(string databaseName, DatabaseSetupResult result)
    {
        var steps = new List<string>
        {
            result.DatabaseCreated ? $"已建立資料庫 {databaseName}" : $"已連線到既有的資料庫 {databaseName}",
            result.TablesCreated ? "已建立資料表與 Stored Procedure" : "資料表已存在，沿用原有資料"
        };

        if (result.SampleDataInserted)
        {
            steps.Add("已匯入範例資料");
        }

        return $"資料庫設定完成：{string.Join("、", steps)}。";
    }
}
