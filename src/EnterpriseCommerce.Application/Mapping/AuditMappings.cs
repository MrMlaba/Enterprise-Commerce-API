using System.Linq.Expressions;
using EnterpriseCommerce.Application.DTOs.Audit;
using EnterpriseCommerce.Domain.Entities;

namespace EnterpriseCommerce.Application.Mapping;

public static class AuditMappings
{
    public static readonly Expression<Func<AuditLog, AuditLogDto>> ToDto = a => new AuditLogDto
    {
        Id = a.Id,
        UserId = a.UserId,
        UserName = a.UserName,
        Action = a.Action,
        EntityName = a.EntityName,
        EntityId = a.EntityId,
        OldValues = a.OldValues,
        NewValues = a.NewValues,
        IpAddress = a.IpAddress,
        Timestamp = a.Timestamp
    };
}
