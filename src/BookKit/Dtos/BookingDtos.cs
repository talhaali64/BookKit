using System.ComponentModel.DataAnnotations;
using BookKit.Models;

namespace BookKit.Dtos;

public record ServiceDto(int Id, string Name, int DurationMinutes, decimal Price, bool IsActive)
{
    public static ServiceDto From(Service s) => new(s.Id, s.Name, s.DurationMinutes, s.Price, s.IsActive);
}

public record ServiceRequest(
    [Required, MaxLength(120)] string Name,
    [Range(5, 480)] int DurationMinutes,
    [Range(0, 100_000)] decimal Price,
    bool IsActive = true);

public record StaffDto(int Id, string Name, int WorkDays, string WorkDaysDisplay,
    int ShiftStartMinutes, int ShiftEndMinutes, bool IsActive)
{
    public static StaffDto From(StaffMember s) => new(
        s.Id, s.Name, s.WorkDays, DisplayDays(s.WorkDays),
        s.ShiftStartMinutes, s.ShiftEndMinutes, s.IsActive);

    private static string DisplayDays(int mask)
    {
        string[] names = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
        return string.Join(", ", names.Where((_, i) => (mask & (1 << i)) != 0));
    }
}

public record StaffRequest(
    [Required, MaxLength(120)] string Name,
    [Range(1, 127)] int WorkDays,
    [Range(0, 1439)] int ShiftStartMinutes,
    [Range(1, 1440)] int ShiftEndMinutes,
    bool IsActive = true);

public record BookingRequest(
    int ServiceId,
    int StaffId,
    DateTime StartUtc,
    [Required, MaxLength(120)] string CustomerName,
    [MaxLength(200)] string CustomerEmail = "",
    [MaxLength(40)] string CustomerPhone = "",
    [MaxLength(500)] string? Notes = null);

public record BookingDto(
    int Id, int ServiceId, string ServiceName, int StaffId, string StaffName,
    string CustomerName, string CustomerEmail, string CustomerPhone, string? Notes,
    DateTime StartUtc, DateTime EndUtc, BookingStatus Status,
    DateTime? ReminderSentAtUtc, DateTime CreatedAtUtc)
{
    public static BookingDto From(Booking b) => new(
        b.Id, b.ServiceId, b.Service?.Name ?? "", b.StaffMemberId, b.Staff?.Name ?? "",
        b.CustomerName, b.CustomerEmail, b.CustomerPhone, b.Notes,
        b.StartUtc, b.EndUtc, b.Status, b.ReminderSentAtUtc, b.CreatedAtUtc);
}
