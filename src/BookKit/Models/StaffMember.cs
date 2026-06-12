using System.ComponentModel.DataAnnotations;

namespace BookKit.Models;

/// <summary>
/// A staff member with a simple weekly schedule: which days they work and the daily
/// start/end of their shift. Any active staff member can perform any active service.
/// </summary>
public class StaffMember
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    /// <summary>Bit flags; Monday = bit 0 … Sunday = bit 6. E.g. Mon–Fri = 0b0011111.</summary>
    public int WorkDays { get; set; } = 0b0111111; // Mon–Sat default

    /// <summary>Shift start, minutes from midnight (e.g. 540 = 09:00).</summary>
    public int ShiftStartMinutes { get; set; } = 9 * 60;

    /// <summary>Shift end, minutes from midnight (e.g. 1020 = 17:00).</summary>
    public int ShiftEndMinutes { get; set; } = 17 * 60;

    public bool IsActive { get; set; } = true;

    public List<Booking> Bookings { get; set; } = [];

    public bool WorksOn(DayOfWeek day)
    {
        // DayOfWeek.Sunday == 0; our bit 0 is Monday.
        var bit = day == DayOfWeek.Sunday ? 6 : (int)day - 1;
        return (WorkDays & (1 << bit)) != 0;
    }
}
