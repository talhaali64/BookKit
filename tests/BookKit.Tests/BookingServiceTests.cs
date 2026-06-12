using BookKit.Data;
using BookKit.Models;
using BookKit.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace BookKit.Tests;

/// <summary>Booking rules against a real (in-memory SQLite) database.</summary>
public sealed class BookingServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly BookingService _service;
    private readonly Service _haircut;
    private readonly StaffMember _staff;

    public BookingServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Booking:SlotStepMinutes"] = "15",
            ["Booking:MinLeadTimeMinutes"] = "60",
        }).Build();
        _service = new BookingService(_db, config);

        _haircut = new Service { Name = "Haircut", DurationMinutes = 30, Price = 25 };
        _staff = new StaffMember
        {
            Name = "A",
            WorkDays = 0b1111111, // every day, so tests don't depend on the calendar
            ShiftStartMinutes = 0,
            ShiftEndMinutes = 24 * 60,
        };
        _db.Services.Add(_haircut);
        _db.Staff.Add(_staff);
        _db.SaveChanges();
    }

    private DateTime TomorrowAt(int hour) => DateTime.UtcNow.Date.AddDays(1).AddHours(hour);

    [Fact]
    public async Task Books_a_free_slot()
    {
        var result = await _service.BookAsync(_haircut.Id, _staff.Id, TomorrowAt(10), "Omar", "", "", null);

        Assert.True(result.Success);
        Assert.Equal(TomorrowAt(10).AddMinutes(30), result.Booking!.EndUtc);
        Assert.Equal(BookingStatus.Confirmed, result.Booking.Status);
    }

    [Fact]
    public async Task Rejects_double_booking_the_same_slot()
    {
        await _service.BookAsync(_haircut.Id, _staff.Id, TomorrowAt(10), "First", "", "", null);

        var second = await _service.BookAsync(_haircut.Id, _staff.Id, TomorrowAt(10), "Second", "", "", null);

        Assert.False(second.Success);
        Assert.Contains("no longer available", second.Error);
    }

    [Fact]
    public async Task Rejects_overlapping_but_not_identical_slot()
    {
        await _service.BookAsync(_haircut.Id, _staff.Id, TomorrowAt(10), "First", "", "", null);

        var overlapping = await _service.BookAsync(
            _haircut.Id, _staff.Id, TomorrowAt(10).AddMinutes(15), "Second", "", "", null);

        Assert.False(overlapping.Success);
    }

    [Fact]
    public async Task Cancelled_bookings_free_their_slot()
    {
        var first = await _service.BookAsync(_haircut.Id, _staff.Id, TomorrowAt(10), "First", "", "", null);
        await _service.SetStatusAsync(first.Booking!.Id, BookingStatus.Cancelled);

        var second = await _service.BookAsync(_haircut.Id, _staff.Id, TomorrowAt(10), "Second", "", "", null);

        Assert.True(second.Success);
    }

    [Fact]
    public async Task Rejects_past_or_too_soon_slots()
    {
        var result = await _service.BookAsync(
            _haircut.Id, _staff.Id, DateTime.UtcNow.AddMinutes(10), "Late", "", "", null);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Requires_a_customer_name()
    {
        var result = await _service.BookAsync(_haircut.Id, _staff.Id, TomorrowAt(10), "  ", "", "", null);

        Assert.False(result.Success);
        Assert.Contains("name", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
