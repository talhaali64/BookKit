using BookKit.Models;

namespace BookKit.Data;

/// <summary>Seeds a believable salon setup so the demo is bookable immediately.</summary>
public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        if (db.Services.Any())
            return;

        var services = new[]
        {
            new Service { Name = "Haircut", DurationMinutes = 30, Price = 25 },
            new Service { Name = "Beard trim", DurationMinutes = 15, Price = 10 },
            new Service { Name = "Hair color", DurationMinutes = 90, Price = 80 },
            new Service { Name = "Facial", DurationMinutes = 45, Price = 40 },
        };
        db.Services.AddRange(services);

        var staff = new[]
        {
            new StaffMember { Name = "Aisha", WorkDays = 0b0111111, ShiftStartMinutes = 9 * 60, ShiftEndMinutes = 17 * 60 },  // Mon–Sat 9–17
            new StaffMember { Name = "Bilal", WorkDays = 0b1111110, ShiftStartMinutes = 11 * 60, ShiftEndMinutes = 19 * 60 }, // Tue–Sun 11–19
            new StaffMember { Name = "Sara",  WorkDays = 0b0011111, ShiftStartMinutes = 9 * 60, ShiftEndMinutes = 13 * 60 },  // Mon–Fri 9–13
        };
        db.Staff.AddRange(staff);
        db.SaveChanges();

        // A few bookings around now so the schedule view isn't empty.
        var today = DateTime.UtcNow.Date;
        db.Bookings.AddRange(
            new Booking
            {
                Service = services[0], Staff = staff[0],
                CustomerName = "Omar Khan", CustomerPhone = "+92 300 0000001",
                StartUtc = today.AddHours(10), EndUtc = today.AddHours(10.5),
                Status = BookingStatus.Completed,
            },
            new Booking
            {
                Service = services[2], Staff = staff[0],
                CustomerName = "Fatima Ali", CustomerEmail = "fatima@example.com",
                StartUtc = today.AddDays(1).AddHours(11), EndUtc = today.AddDays(1).AddHours(12.5),
            },
            new Booking
            {
                Service = services[1], Staff = staff[1],
                CustomerName = "Hassan Raza", CustomerPhone = "+92 300 0000002",
                StartUtc = today.AddDays(1).AddHours(14), EndUtc = today.AddDays(1).AddHours(14.25),
            });

        db.SaveChanges();
    }
}
