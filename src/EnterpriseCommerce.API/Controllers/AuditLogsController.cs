using EnterpriseCommerce.Application.DTOs.Audit;
using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseCommerce.API.Controllers;

// Admin-only: audit entries expose every user's activity (including other users' IP addresses and
// account-level events), which is more sensitive than anything a Manager needs day-to-day.
[Authorize(Policy = "AdminOnly")]
public class AuditLogsController : ApiControllerBase
{
    private readonly IAuditService _auditService;

    public AuditLogsController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs(
        [FromQuery] AuditLogQueryParameters query, CancellationToken cancellationToken) =>
        Ok(await _auditService.GetPagedAsync(query, cancellationToken));
}
