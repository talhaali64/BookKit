using BookKit.Models;
using BookKit.Services;

namespace BookKit.Tests;

public class SlotCalculatorTests
{
    // Monday 2026-06-15; "now" is the previous day so lead time never interferes unless a test wants it to.
    private static readonly DateTime Day = new(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime NowFarBefore = Day.AddDays(-1);

    private static StaffMember NineToFive() => new()
    {
        Id = 1,
        Name = "A",
        WorkDays = 0b0011111, // Mon–Fri
        ShiftStartMinutes = 9 * 60,
        ShiftEndMinutes = 17 * 60,
    };

    [Fact]
    public void Slots_span_the_shift_at_step_intervals()
    {
        var slots = SlotCalculator.FreeSlots(Day, NineToFive(), 30, [], NowFarBefore);

        Assert.Equal(Day.AddHours(9), slots.First());
        Assert.Equal(Day.AddHours(16.5), slots.Last()); // last 30-min slot ends exactly at 17:00
        Assert.Equal(31, slots.Count); // (8h − 30min) / 15min + 1
    }

    [Fact]
    public void No_slots_on_a_day_off()
    {
        var sunday = new DateTime(2026, 6, 14, 0, 0, 0, DateTimeKind.Utc);
        var slots = SlotCalculator.FreeSlots(sunday, NineToFive(), 30, [], NowFarBefore);
        Assert.Empty(slots);
    }

    [Fact]
    public void Long_services_must_fit_before_shift_end()
    {
        var slots = SlotCalculator.FreeSlots(Day, NineToFive(), 90, [], NowFarBefore);
        Assert.Equal(Day.AddMinutes(15 * 60 + 30), slots.Last()); // 15:30 + 90min = 17:00
    }

    [Fact]
    public void Existing_bookings_block_overlapping_starts()
    {
        var booking = new Booking { StartUtc = Day.AddHours(10), EndUtc = Day.AddHours(10.5) };

        var slots = SlotCalculator.FreeSlots(Day, NineToFive(), 30, [booking], NowFarBefore);

        // 9:45 (ends 10:15), 10:00, 10:15 (ends 10:45) all overlap the 10:00–10:30 booking.
        Assert.DoesNotContain(Day.AddMinutes(9 * 60 + 45), slots);
        Assert.DoesNotContain(Day.AddHours(10), slots);
        Assert.DoesNotContain(Day.AddMinutes(10 * 60 + 15), slots);
        // 9:30 (ends exactly 10:00) and 10:30 (starts exactly at booking end) are fine.
        Assert.Contains(Day.AddMinutes(9 * 60 + 30), slots);
        Assert.Contains(Day.AddMinutes(10 * 60 + 30), slots);
    }

    [Fact]
    public void Lead_time_hides_slots_too_soon_to_book()
    {
        var now = Day.AddHours(10); // it's already 10:00 on the day
        var slots = SlotCalculator.FreeSlots(Day, NineToFive(), 30, [], now, new SlotCalculator.Options(MinLeadTimeMinutes: 60));

        Assert.Equal(Day.AddHours(11), slots.First()); // nothing before now + 1h
    }

    [Fact]
    public void Sunday_maps_to_the_seventh_bit()
    {
        var sundayWorker = new StaffMember { WorkDays = 0b1000000 };
        Assert.True(sundayWorker.WorksOn(DayOfWeek.Sunday));
        Assert.False(sundayWorker.WorksOn(DayOfWeek.Monday));
    }
}
