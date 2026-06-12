using BookKit.Models;

namespace BookKit.Services;

/// <summary>
/// Pure availability math: given a staff member's shift, a service duration, and the
/// day's existing bookings, produce the free start times. No I/O — fully unit-testable.
/// </summary>
public static class SlotCalculator
{
    public record Options(
        int StepMinutes = 15,
        int MinLeadTimeMinutes = 60);

    /// <param name="dayUtc">The (UTC) date being queried; time-of-day is ignored.</param>
    /// <param name="existing">Bookings for this staff member that overlap the day (any status filtering done by caller).</param>
    /// <param name="nowUtc">Injected clock for testability.</param>
    public static IReadOnlyList<DateTime> FreeSlots(
        DateTime dayUtc,
        StaffMember staff,
        int serviceDurationMinutes,
        IEnumerable<Booking> existing,
        DateTime nowUtc,
        Options? options = null)
    {
        options ??= new Options();

        if (!staff.WorksOn(dayUtc.DayOfWeek))
            return [];

        var day = dayUtc.Date;
        var shiftStart = day.AddMinutes(staff.ShiftStartMinutes);
        var shiftEnd = day.AddMinutes(staff.ShiftEndMinutes);
        var earliestStart = nowUtc.AddMinutes(options.MinLeadTimeMinutes);

        var busy = existing
            .Select(b => (b.StartUtc, b.EndUtc))
            .OrderBy(b => b.StartUtc)
            .ToList();

        var slots = new List<DateTime>();
        for (var start = shiftStart; start.AddMinutes(serviceDurationMinutes) <= shiftEnd; start = start.AddMinutes(options.StepMinutes))
        {
            if (start < earliestStart)
                continue;

            var end = start.AddMinutes(serviceDurationMinutes);
            var overlaps = busy.Any(b => start < b.EndUtc && end > b.StartUtc);
            if (!overlaps)
                slots.Add(start);
        }

        return slots;
    }
}
