using LikeList.Common.Models;
using LikeList.Web.ApiClients;
using LikeList.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Web.Controllers;

/// <summary>
/// 喜好清單的頁面，包含查詢、新增、修改和刪除。
/// 這裡只處理畫面的流程，資料都透過 LikeListApiClient 向 Application Server 取得或修改。
/// </summary>
public class LikeListController : Controller
{
    private const string NotFoundMessage = "找不到這筆喜好紀錄，可能已被刪除。";

    private readonly LikeListApiClient _api;

    public LikeListController(LikeListApiClient api)
    {
        _api = api;
    }

    #region 查詢

    // GET: /LikeList
    public async Task<IActionResult> Index()
    {
        // 系統只給一個人使用，所以直接取第一位使用者
        var users = await _api.GetUsersAsync();
        var currentUser = users.FirstOrDefault();

        IReadOnlyList<LikeItem> items = currentUser == null
            ? []
            : await _api.GetLikeListAsync(currentUser.UserId);

        var model = new LikeListIndexViewModel
        {
            CurrentUser = currentUser,
            Items = items
        };

        return View(model);
    }

    #endregion

    #region 新增

    // GET: /LikeList/Create?userId=A1236456789
    public async Task<IActionResult> Create(string? userId)
    {
        var user = string.IsNullOrEmpty(userId) ? null : await _api.GetUserAsync(userId);
        if (user == null)
        {
            TempData["ErrorMessage"] = "找不到此使用者。";
            return RedirectToAction(nameof(Index));
        }

        // 扣款帳號先帶入使用者的帳號，數量預設為 1
        var model = new LikeItemFormViewModel
        {
            UserId = user.UserId,
            UserName = user.UserName,
            Account = user.Account,
            PurchaseQuantity = 1
        };

        return View(model);
    }

    // POST: /LikeList/Create
    [HttpPost]
    public async Task<IActionResult> Create(LikeItemFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _api.AddAsync(model.ToRequest());
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
            return View(model);
        }

        TempData["SuccessMessage"] = $"已新增「{model.ProductName}」。";
        return RedirectToAction(nameof(Index));
    }

    #endregion

    #region 修改

    // GET: /LikeList/Edit/5（5 是喜好清單的流水序號 SN）
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _api.GetLikeItemAsync(id);
        if (item == null)
        {
            TempData["ErrorMessage"] = NotFoundMessage;
            return RedirectToAction(nameof(Index));
        }

        return View(LikeItemFormViewModel.FromLikeItem(item));
    }

    // POST: /LikeList/Edit/5
    [HttpPost]
    public async Task<IActionResult> Edit(LikeItemFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _api.UpdateAsync(model.SN, model.ToRequest());
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage);
            return View(model);
        }

        TempData["SuccessMessage"] = $"已更新「{model.ProductName}」。";
        return RedirectToAction(nameof(Index));
    }

    #endregion

    #region 刪除

    // GET: /LikeList/Delete/5，顯示確認畫面
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _api.GetLikeItemAsync(id);
        if (item == null)
        {
            TempData["ErrorMessage"] = NotFoundMessage;
            return RedirectToAction(nameof(Index));
        }

        return View(item);
    }

    // POST: /LikeList/Delete/5，按下確定後才會刪除
    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _api.DeleteAsync(id);

        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = "已刪除喜好商品。";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }

        return RedirectToAction(nameof(Index));
    }

    #endregion
}
