using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DkPowerPriceOptimizer.Api.Controllers;

/// <summary>
/// Answers 503 with a readable message when the upstream price service fails or
/// rejects the request and there are no cached prices to fall back on.
/// </summary>
public sealed class PricesUnavailableFilter : IExceptionFilter
{
    private readonly ILogger<PricesUnavailableFilter> _logger;

    public PricesUnavailableFilter(ILogger<PricesUnavailableFilter> logger) => _logger = logger;

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not HttpRequestException)
        {
            return;
        }

        _logger.LogError(context.Exception, "Could not fetch prices");
        context.Result = new ObjectResult(new { error = "prices are temporarily unavailable, try again in a minute." })
        {
            StatusCode = StatusCodes.Status503ServiceUnavailable
        };
        context.ExceptionHandled = true;
    }
}
