using Microsoft.AspNetCore.Mvc;

namespace EnterpriseCommerce.API.Controllers;

// Route prefix carries the API version explicitly. A future v2 controller sits alongside these
// under "api/v2/[controller]" without touching v1's routes or behavior — see README, API Versioning.
[ApiController]
[Route("api/v1/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
}
