using System.Text;
using System.Text.Json;
using BookKit.Data;
using BookKit.Models;
using Microsoft.EntityFrameworkCore;

namespace BookKit.Workers;

/// <summary>
/// Sends a reminder once per confirmed booking when it enters the reminder window
/// (default: 24h before start). Delivery is a webhook POST (SMS/email gateways,
/// Zapier, n8n); without a configured webhook it logs, so the demo still shows the flow.
/// </summary>
public class ReminderWorker(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpFactory,
    IConfiguration config,
    ILogger<ReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollSeconds = config.GetValue("Reminders:PollSeconds", 60);
        logger.LogInformation("Reminder worker started (poll every {Seconds}s).", pollSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(pollSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SendDueRemindersAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Reminder tick failed.");
            }
        }
    }

    private async Task SendDueRemindersAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var windowHours = config.GetValue("Reminders:HoursBeforeStart", 24);
        var now = DateTime.UtcNow;
        var windowEnd = now.AddHours(windowHours);

        var due = await db.Bookings
            .Include(b => b.Service).Include(b => b.Staff)
            .Where(b => b.Status == BookingStatus.Confirmed &&
                        b.ReminderSentAtUtc == null &&
                        b.StartUtc > now && b.StartUtc <= windowEnd)
            .ToListAsync(ct);

        foreach (var booking in due)
        {
            await DeliverAsync(booking, ct);
            booking.ReminderSentAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task DeliverAsync(Booking booking, CancellationToken ct)
    {
        var message = $"Reminder: {booking.CustomerName}, your '{booking.Service?.Name}' with " +
                      $"{booking.Staff?.Name} is on {booking.StartUtc:MMM dd 'at' HH:mm} UTC.";

        var webhookUrl = config["Reminders:WebhookUrl"];
        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            logger.LogInformation("Reminder (no webhook configured, logged only): {Message}", message);
            return;
        }

        var payload = new
        {
            booking_id = booking.Id,
            customer = booking.CustomerName,
            phone = booking.CustomerPhone,
            email = booking.CustomerEmail,
            service = booking.Service?.Name,
            staff = booking.Staff?.Name,
            start_utc = booking.StartUtc,
            message,
        };

        try
        {
            var http = httpFactory.CreateClient("reminders");
            using var body = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await http.PostAsync(webhookUrl, body, ct);
            if (!response.IsSuccessStatusCode)
                logger.LogWarning("Reminder webhook returned {Status} for booking {Id}.", (int)response.StatusCode, booking.Id);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Reminder webhook failed for booking {Id}.", booking.Id);
        }
    }
}
