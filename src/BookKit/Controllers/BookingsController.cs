using BookKit.Data;
using BookKit.Dtos;
using BookKit.Models;
using BookKit.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookKit.Controllers;

[ApiController]
[Route("api")]
public class BookingsController(AppDbContext db, BookingService bookings) : ControllerBase
{
    /// <summary>Free slots for a service+staff on a given UTC date (yyyy-MM-dd).</summary>
    [HttpGet("availability")]
    public async Task<IEnumerable<DateTime>> Availability(
        [FromQuery] int serviceId, [FromQuery] int staffId, [FromQuery] DateTime date)
        => await bookings.GetFreeSlotsAsync(serviceId, staffId, DateTime.SpecifyKind(date, DateTimeKind.Utc));

    [HttpGet("bookings")]
    public async Task<IEnumerable<BookingDto>> GetAll(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] BookingStatus? status)
    {
        var query = db.Bookings.Include(b => b.Service).Include(b => b.Staff).AsQueryable();
        if (from is not null)
            query = query.Where(b => b.StartUtc >= from);
        if (to is not null)
            query = query.Where(b => b.StartUtc < to);
        if (status is not null)
            query = query.Where(b => b.Status == status);

        return (await query.OrderBy(b => b.StartUtc).Take(500).ToListAsync()).Select(BookingDto.From);
    }

    [HttpPost("bookings")]
    public async Task<ActionResult<BookingDto>> Create(BookingRequest request)
    {
        var result = await bookings.BookAsync(
            request.ServiceId, request.StaffId,
            DateTime.SpecifyKind(request.StartUtc, DateTimeKind.Utc),
            request.CustomerName, request.CustomerEmail, request.CustomerPhone, request.Notes,
            HttpContext.RequestAborted);

        if (!result.Success)
            return Conflict(new { error = result.Error });

        return CreatedAtAction(nameof(GetAll), BookingDto.From(result.Booking!));
    }

    [HttpPost("bookings/{id:int}/cancel")]
    public Task<ActionResult<BookingDto>> Cancel(int id) => SetStatus(id, BookingStatus.Cancelled);

    [HttpPost("bookings/{id:int}/complete")]
    public Task<ActionResult<BookingDto>> Complete(int id) => SetStatus(id, BookingStatus.Completed);

    [HttpPost("bookings/{id:int}/no-show")]
    public Task<ActionResult<BookingDto>> NoShow(int id) => SetStatus(id, BookingStatus.NoShow);

    private async Task<ActionResult<BookingDto>> SetStatus(int id, BookingStatus status)
    {
        var result = await bookings.SetStatusAsync(id, status);
        if (result.Booking is null)
            return NotFound();
        return BookingDto.From(result.Booking);
    }
}
