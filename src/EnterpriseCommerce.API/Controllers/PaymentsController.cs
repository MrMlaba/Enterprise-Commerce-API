using EnterpriseCommerce.Application.DTOs.Payments;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseCommerce.API.Controllers;

[Authorize]
public class PaymentsController : ApiControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ICurrentUserService _currentUser;

    public PaymentsController(IPaymentService paymentService, ICurrentUserService currentUser)
    {
        _paymentService = paymentService;
        _currentUser = currentUser;
    }

    [HttpPost]
    public async Task<ActionResult<PaymentDto>> CreatePayment(CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var payment = await _paymentService.CreatePaymentAsync(request.OrderId, UserId, IsPrivileged, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, payment);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PaymentDto>> GetPayment(Guid id, CancellationToken cancellationToken) =>
        Ok(await _paymentService.GetPaymentByIdAsync(id, UserId, IsPrivileged, cancellationToken));

    private Guid UserId => _currentUser.UserId!.Value;
    private bool IsPrivileged => _currentUser.IsInRole(Roles.Admin) || _currentUser.IsInRole(Roles.Manager);
}
