using System.ComponentModel.DataAnnotations;

namespace BookKit.Models;

public class Booking
{
    public int Id { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public int StaffMemberId { get; set; }
    public StaffMember? Staff { get; set; }

    [Required, MaxLength(120)]
    public string CustomerName { get; set; } = "";

    [MaxLength(200)]
    public string CustomerEmail { get; set; } = "";

    [MaxLength(40)]
    public string CustomerPhone { get; set; } = "";

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    /// <summary>Set when the reminder worker has delivered the upcoming-appointment reminder.</summary>
    public DateTime? ReminderSentAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum BookingStatus
{
    Confirmed = 0,
    Cancelled = 1,
    Completed = 2,
    NoShow = 3,
}
