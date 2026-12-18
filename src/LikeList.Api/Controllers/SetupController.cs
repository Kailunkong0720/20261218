using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Api.Controllers;

/// <summary>
/// 資料庫設定的 API（展示層）。
/// GET 取得目前的設定狀態，不會回傳帳號密碼。
/// POST 執行設定，成功回傳 200，輸入錯誤或連不上資料庫回傳 400，已經設定過回傳 409。
/// </summary>
[ApiController]
[Route("api/setup")]
public class SetupController : ControllerBase
{
    private readonly IDatabaseSetupService _setupService;

    public SetupController(IDatabaseSetupService setupService)
    {
        _setupService = setupService;
    }

    // GET api/setup
    [HttpGet]
    public ActionResult<DatabaseStatus> GetStatus()
    {
        return Ok(_setupService.GetStatus());
    }

    // POST api/setup
    [HttpPost]
    public async Task<ActionResult<DatabaseSetupResult>> Setup(DatabaseSetupRequest request)
    {
        var result = await _setupService.SetupAsync(request);
        if (result.IsSuccess)
        {
            return Ok(result.Data);
        }

        int statusCode = result.ErrorType == ServiceErrorType.Conflict
            ? StatusCodes.Status409Conflict
            : StatusCodes.Status400BadRequest;

        return Problem(detail: result.ErrorMessage, statusCode: statusCode);
    }
}
