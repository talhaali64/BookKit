using BookKit.Data;
using BookKit.Models;
using Microsoft.EntityFrameworkCore;

namespace BookKit.Services;

/// <summary>
/// Booking rules shared by the REST API and the Blazor UI: validates the slot is real
/// (inside the shift, not in the past, no double-booking) before creating.
/// </summary>
public class BookingService(AppDbContext db, IConfiguration config)
{
    public record Result(Booking? Booking, string? Error)
    {
        public bool Success => Booking is not null && Error is null;
    }

    public async Task<IReadOnlyList<DateTime>> GetFreeSlotsAsync(
        int serviceId, int staffId, DateTime dayUtc, CancellationToken ct = default)
    {
        var service = await db.Services.FindAsync([serviceId], ct);
        var staff = await db.Staff.FindAsync([staffId], ct);
        if (service is null || staff is null)
            return [];

        var dayStart = dayUtc.Date;
        var dayEnd = dayStart.AddDays(1);
        var existing = await db.Bookings
            .Where(b => b.StaffMemberId == staffId &&
                        b.Status == BookingStatus.Confirmed &&
                        b.StartUtc < dayEnd && b.EndUtc > dayStart)
            .ToListAsync(ct);

        return SlotCalculator.FreeSlots(
            dayStart, staff, service.DurationMinutes, existing, DateTime.UtcNow, GetOptions());
    }

    public async Task<Result> BookAsync(
        int serviceId, int staffId, DateTime startUtc,
        string customerName, string customerEmail, string customerPhone, string? notes,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            return new Result(null, "Customer name is required.");

        var service = await db.Services.FindAsync([serviceId], ct);
        if (service is null || !service.IsActive)
            return new Result(null, "Unknown service.");

        var staff = await db.Staff.FindAsync([staffId], ct);
        if (staff is null || !staff.IsActive)
            return new Result(null, "Unknown staff member.");

        // The requested start must be one of the currently-free slots — this re-checks
        // shift hours, lead time, and double-booking in one place.
        var free = await GetFreeSlotsAsync(serviceId, staffId, startUtc.Date, ct);
        if (!free.Contains(startUtc))
            return new Result(null, "That slot is no longer available.");

        var booking = new Booking
        {
            ServiceId = serviceId,
            StaffMemberId = staffId,
            StartUtc = startUtc,
            EndUtc = startUtc.AddMinutes(service.DurationMinutes),
            CustomerName = customerName.Trim(),
            CustomerEmail = customerEmail.Trim(),
            CustomerPhone = customerPhone.Trim(),
            Notes = notes,
        };

        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);

        booking.Service = service;
        booking.Staff = staff;
        return new Result(booking, null);
    }

    public async Task<Result> SetStatusAsync(int bookingId, BookingStatus status, CancellationToken ct = default)
    {
        var booking = await db.Bookings.Include(b => b.Service).Include(b => b.Staff)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null)
            return new Result(null, null);

        booking.Status = status;
        await db.SaveChangesAsync(ct);
        return new Result(booking, null);
    }

    private SlotCalculator.Options GetOptions() => new(
        StepMinutes: config.GetValue("Booking:SlotStepMinutes", 15),
        MinLeadTimeMinutes: config.GetValue("Booking:MinLeadTimeMinutes", 60));
}
