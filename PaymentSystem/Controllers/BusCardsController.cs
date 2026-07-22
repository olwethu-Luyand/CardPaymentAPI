using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaymentSystem.Data;
using PaymentSystem.Models;

namespace PaymentSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BusCardsController : ControllerBase
{
    private readonly PaymentDbContext _context;

    public BusCardsController(PaymentDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<IActionResult> CreateBusCard(
        [FromBody] BusCard busCard
    )
    {
        bool cardNumberExists = await _context.BusCards
            .AnyAsync(card => card.CardNumber == busCard.CardNumber);

        if (cardNumberExists)
        {
            return BadRequest(new
            {
                message = "A bus card with this card number already exists."
            });
        }

        busCard.BusCardId = 0;
        busCard.CreatedAt = DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(busCard.Status))
        {
            busCard.Status = "Active";
        }

        _context.BusCards.Add(busCard);
        await _context.SaveChangesAsync();

        return StatusCode(201, new
        {
            message = "Bus card created successfully.",
            card = busCard
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetBusCards()
    {
        var cards = await _context.BusCards
            .OrderBy(card => card.BusCardId)
            .ToListAsync();

        return Ok(cards);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetBusCardById(int id)
    {
        var card = await _context.BusCards.FindAsync(id);

        if (card == null)
        {
            return NotFound(new
            {
                message = $"Bus card with ID {id} was not found."
            });
        }

        return Ok(card);
    }
}