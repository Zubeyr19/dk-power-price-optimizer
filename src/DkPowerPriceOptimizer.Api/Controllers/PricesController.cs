using DkPowerPriceOptimizer.Api.Models;
using DkPowerPriceOptimizer.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DkPowerPriceOptimizer.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class PricesController : ControllerBase
{
    private readonly IPriceQueryService _priceQuery;
    private readonly ILogger<PricesController> _logger;

    public PricesController(IPriceQueryService priceQuery, ILogger<PricesController> logger)
    {
        _priceQuery = priceQuery;
        _logger = logger;
    }

    /// <summary>Today's hourly prices (DKK/kWh) for a price area.</summary>
    [HttpGet("prices")]
    [ProducesResponseType(typeof(IReadOnlyList<HourlyPrice>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPrices(
        [FromQuery] string area = PriceArea.Dk1,
        CancellationToken cancellationToken = default)
    {
        var normalized = PriceArea.Normalize(area);
        if (normalized is null)
        {
            return BadRequest(new { error = "area must be either DK1 or DK2." });
        }

        var prices = await _priceQuery.GetTodayAsync(normalized, cancellationToken);
        return Ok(prices);
    }

    /// <summary>The N cheapest upcoming hours plus a run-now-vs-wait recommendation.</summary>
    [HttpGet("cheapest")]
    [ProducesResponseType(typeof(CheapestHoursResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCheapest(
        [FromQuery] string area = PriceArea.Dk1,
        [FromQuery] int hours = 3,
        CancellationToken cancellationToken = default)
    {
        var normalized = PriceArea.Normalize(area);
        if (normalized is null)
        {
            return BadRequest(new { error = "area must be either DK1 or DK2." });
        }

        if (hours is < 1 or > 24)
        {
            return BadRequest(new { error = "hours must be between 1 and 24." });
        }

        var result = await _priceQuery.GetCheapestAsync(normalized, hours, cancellationToken);
        return Ok(result);
    }
}
