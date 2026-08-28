using EnterpriseCommerce.Application.DTOs.Cart;
using EnterpriseCommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseCommerce.API.Controllers;

[Authorize]
public class CartController : ApiControllerBase
{
    private readonly ICartService _cartService;
    private readonly ICurrentUserService _currentUser;

    public CartController(ICartService cartService, ICurrentUserService currentUser)
    {
        _cartService = cartService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken cancellationToken) =>
        Ok(await _cartService.GetCartAsync(UserId, cancellationToken));

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem(AddCartItemRequest request, CancellationToken cancellationToken) =>
        Ok(await _cartService.AddItemAsync(UserId, request, cancellationToken));

    [HttpPut("items/{productId:guid}")]
    public async Task<ActionResult<CartDto>> UpdateItem(Guid productId, UpdateCartItemRequest request, CancellationToken cancellationToken) =>
        Ok(await _cartService.UpdateItemQuantityAsync(UserId, productId, request, cancellationToken));

    [HttpDelete("items/{productId:guid}")]
    public async Task<ActionResult<CartDto>> RemoveItem(Guid productId, CancellationToken cancellationToken) =>
        Ok(await _cartService.RemoveItemAsync(UserId, productId, cancellationToken));

    [HttpDelete]
    public async Task<IActionResult> ClearCart(CancellationToken cancellationToken)
    {
        await _cartService.ClearCartAsync(UserId, cancellationToken);
        return NoContent();
    }

    // [Authorize] guarantees a valid subject claim was present, so UserId is never null here.
    private Guid UserId => _currentUser.UserId!.Value;
}
