using BookKit.Data;
using BookKit.Dtos;
using BookKit.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookKit.Controllers;

/// <summary>Services and staff management.</summary>
[ApiController]
[Route("api")]
public class CatalogController(AppDbContext db) : ControllerBase
{
    [HttpGet("services")]
    public async Task<IEnumerable<ServiceDto>> GetServices()
        => (await db.Services.OrderBy(s => s.Id).ToListAsync()).Select(ServiceDto.From);

    [HttpPost("services")]
    public async Task<ActionResult<ServiceDto>> CreateService(ServiceRequest request)
    {
        var service = new Service
        {
            Name = request.Name,
            DurationMinutes = request.DurationMinutes,
            Price = request.Price,
            IsActive = request.IsActive,
        };
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetServices), ServiceDto.From(service));
    }

    [HttpPut("services/{id:int}")]
    public async Task<ActionResult<ServiceDto>> UpdateService(int id, ServiceRequest request)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null)
            return NotFound();

        service.Name = request.Name;
        service.DurationMinutes = request.DurationMinutes;
        service.Price = request.Price;
        service.IsActive = request.IsActive;
        await db.SaveChangesAsync();
        return ServiceDto.From(service);
    }

    [HttpGet("staff")]
    public async Task<IEnumerable<StaffDto>> GetStaff()
        => (await db.Staff.OrderBy(s => s.Id).ToListAsync()).Select(StaffDto.From);

    [HttpPost("staff")]
    public async Task<ActionResult<StaffDto>> CreateStaff(StaffRequest request)
    {
        if (request.ShiftEndMinutes <= request.ShiftStartMinutes)
            return BadRequest("Shift end must be after shift start.");

        var staff = new StaffMember
        {
            Name = request.Name,
            WorkDays = request.WorkDays,
            ShiftStartMinutes = request.ShiftStartMinutes,
            ShiftEndMinutes = request.ShiftEndMinutes,
            IsActive = request.IsActive,
        };
        db.Staff.Add(staff);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetStaff), StaffDto.From(staff));
    }

    [HttpPut("staff/{id:int}")]
    public async Task<ActionResult<StaffDto>> UpdateStaff(int id, StaffRequest request)
    {
        if (request.ShiftEndMinutes <= request.ShiftStartMinutes)
            return BadRequest("Shift end must be after shift start.");

        var staff = await db.Staff.FindAsync(id);
        if (staff is null)
            return NotFound();

        staff.Name = request.Name;
        staff.WorkDays = request.WorkDays;
        staff.ShiftStartMinutes = request.ShiftStartMinutes;
        staff.ShiftEndMinutes = request.ShiftEndMinutes;
        staff.IsActive = request.IsActive;
        await db.SaveChangesAsync();
        return StaffDto.From(staff);
    }
}
