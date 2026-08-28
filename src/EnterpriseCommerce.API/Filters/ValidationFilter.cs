using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EnterpriseCommerce.API.Filters;

/// <summary>
/// Merges leftover DataAnnotations ModelState errors (RefreshTokenRequest, CancelOrderRequest, etc. —
/// the handful of DTOs deliberately kept on DataAnnotations, see README) with FluentValidation results
/// for any action argument whose type has a registered IValidator&lt;T&gt;, into a single
/// { title, status, errors } ValidationProblemDetails response. Registered globally in Program.cs with
/// ApiBehaviorOptions.SuppressModelStateInvalidFilter = true so [ApiController]'s own automatic 400
/// short-circuit doesn't run first and produce a differently-shaped response.
/// </summary>
public class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _serviceProvider;

    public ValidationFilter(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new Dictionary<string, List<string>>();

        foreach (var (key, entry) in context.ModelState)
        {
            if (entry.ValidationState != ModelValidationState.Invalid) continue;
            foreach (var error in entry.Errors)
            {
                AddError(errors, ToCamelCase(key), error.ErrorMessage);
            }
        }

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (_serviceProvider.GetService(validatorType) is not IValidator validator) continue;

            var validationContext = new ValidationContext<object>(argument);
            var result = await validator.ValidateAsync(validationContext);
            foreach (var error in result.Errors)
            {
                AddError(errors, ToCamelCase(error.PropertyName), error.ErrorMessage);
            }
        }

        if (errors.Count > 0)
        {
            var problemDetails = new ValidationProblemDetails(errors.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray()))
            {
                Title = "Validation failed",
                Status = StatusCodes.Status400BadRequest
            };
            context.Result = new BadRequestObjectResult(problemDetails);
            return;
        }

        await next();
    }

    private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out var list))
        {
            list = [];
            errors[key] = list;
        }

        if (!list.Contains(message)) list.Add(message);
    }

    // Handles nested paths (e.g. "ShippingAddress.Street" -> "shippingAddress.street") so the error
    // key always matches the camelCase JSON property the client actually sent.
    private static string ToCamelCase(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;

        var parts = name.Split('.');
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0) continue;
            parts[i] = char.ToLowerInvariant(parts[i][0]) + parts[i][1..];
        }

        return string.Join('.', parts);
    }
}
