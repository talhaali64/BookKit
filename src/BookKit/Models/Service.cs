using System.ComponentModel.DataAnnotations;

namespace BookKit.Models;

/// <summary>A bookable offering: "Haircut, 30 min, $25".</summary>
public class Service
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Range(5, 8 * 60)]
    public int DurationMinutes { get; set; } = 30;

    [Range(0, 100_000)]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public List<Booking> Bookings { get; set; } = [];
}
