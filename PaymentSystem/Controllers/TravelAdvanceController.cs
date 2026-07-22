using Microsoft.AspNetCore.Mvc;
using PaymentSystem.Models;
using PaymentSystem.Services;

namespace PaymentSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TravelAdvanceController : ControllerBase
{
    private readonly TravelAdvanceService _travelAdvanceService;

    public TravelAdvanceController(
        TravelAdvanceService travelAdvanceService
    )
    {
        _travelAdvanceService = travelAdvanceService;
    }

    [HttpPost]
    public async Task<IActionResult> RequestTravelAdvance(
        [FromBody] TravelAdvanceRequest request
    )
    {
        var response =
            await _travelAdvanceService.RequestAdvanceAsync(request);

        if (!response.Success)
        {
            return BadRequest(response);
        }

        return Ok(response);
    }
}