using LikeList.Common.Models;
using LikeList.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Api.Controllers;

/// <summary>
/// 使用者的 API，只有查詢。
/// </summary>
[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    // GET api/users
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<User>>> GetAll()
    {
        return Ok(await _userService.GetAllAsync());
    }

    // GET api/users/A1236456789
    [HttpGet("{userId}")]
    public async Task<ActionResult<User>> GetById(string userId)
    {
        var user = await _userService.GetByIdAsync(userId);
        if (user == null)
        {
            return Problem(detail: "找不到此使用者。", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(user);
    }
}
