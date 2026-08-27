using EnterpriseCommerce.Application.DTOs.Auth;
using EnterpriseCommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseCommerce.API.Controllers;

[Authorize]
public class UsersController : ApiControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUser;

    public UsersController(IAuthService authService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetMe(CancellationToken cancellationToken)
    {
        // [Authorize] guarantees a valid subject claim was present, so UserId is never null here.
        var user = await _authService.GetCurrentUserAsync(_currentUser.UserId!.Value, cancellationToken);
        return Ok(user);
    }
}
