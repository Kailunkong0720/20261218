using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Api.Controllers;

/// <summary>
/// 喜好清單的 API（展示層）。收到請求後交給業務層處理，再把結果轉成 HTTP 狀態碼和 JSON。
/// 查詢成功回傳 200，新增 201，修改和刪除 204。
/// 輸入錯誤回傳 400，找不到資料回傳 404，原因放在 ProblemDetails 的 detail。
/// </summary>
[ApiController]
[Route("api/likelist")]
public class LikeListController : ControllerBase
{
    private const string NotFoundMessage = "找不到這筆喜好紀錄，可能已被刪除。";

    private readonly ILikeListService _likeListService;

    public LikeListController(ILikeListService likeListService)
    {
        _likeListService = likeListService;
    }

    // GET api/likelist?userId=A1236456789
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LikeItem>>> GetByUser([FromQuery] string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Problem(detail: "請指定使用者。", statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(await _likeListService.GetByUserAsync(userId));
    }

    // GET api/likelist/5
    [HttpGet("{sn:int}")]
    public async Task<ActionResult<LikeItem>> GetBySn(int sn)
    {
        var item = await _likeListService.GetBySnAsync(sn);
        if (item == null)
        {
            return Problem(detail: NotFoundMessage, statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(item);
    }

    // POST api/likelist
    [HttpPost]
    public async Task<ActionResult<LikeItem>> Create(LikeItemRequest request)
    {
        var item = request.ToLikeItem();

        var result = await _likeListService.AddAsync(item);
        if (!result.IsSuccess)
        {
            return ToProblem(result);
        }

        // 回傳 201，Location 標頭是新資料的網址，內容有算好的金額
        return CreatedAtAction(nameof(GetBySn), new { sn = item.SN }, item);
    }

    // PUT api/likelist/5
    [HttpPut("{sn:int}")]
    public async Task<IActionResult> Update(int sn, LikeItemRequest request)
    {
        var result = await _likeListService.UpdateAsync(request.ToLikeItem(sn));

        return result.IsSuccess ? NoContent() : ToProblem(result);
    }

    // DELETE api/likelist/5
    [HttpDelete("{sn:int}")]
    public async Task<IActionResult> Delete(int sn)
    {
        var result = await _likeListService.DeleteAsync(sn);

        return result.IsSuccess ? NoContent() : ToProblem(result);
    }

    /// <summary>把業務層的錯誤轉成 400 或 404，訊息放在 detail</summary>
    private ObjectResult ToProblem(ServiceResult result)
    {
        int statusCode = result.ErrorType == ServiceErrorType.NotFound
            ? StatusCodes.Status404NotFound
            : StatusCodes.Status400BadRequest;

        return Problem(detail: result.ErrorMessage, statusCode: statusCode);
    }
}
