using CAEPS.Data;
using CAEPS.Models;
using CAEPS.Models.ViewModels;
using CAEPS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CAEPS.Controllers;

public class HomeController : Controller
{
    private readonly CAEPSDbContext _context;
    private readonly CAEPSPolicyService _policyService;

    public HomeController(CAEPSDbContext context, CAEPSPolicyService policyService)
    {
        _context = context;
        _policyService = policyService;
    }

    public async Task<IActionResult> Index()
    {
        var viewModel = new DashboardViewModel
        {
            Assets = await _context.Assets
                .OrderBy(a => a.AssetTag)
                .ToListAsync(),
            Users = await _context.UserAccounts
                .OrderBy(u => u.Role)
                .ThenBy(u => u.FullName)
                .ToListAsync(),
            Reservations = await _context.Reservations
                .Include(r => r.Asset)
                .Include(r => r.UserAccount)
                .OrderByDescending(r => r.StartTime)
                .ToListAsync(),
            ActiveCustodyLogs = await _context.CustodyLogs
                .Include(c => c.Asset)
                .Include(c => c.UserAccount)
                .Where(c => c.ReturnedAt == null)
                .OrderBy(c => c.DueAt)
                .ToListAsync(),
            ReturnedCustodyLogs = await _context.CustodyLogs
                .Include(c => c.Asset)
                .Include(c => c.UserAccount)
                .Where(c => c.ReturnedAt != null)
                .OrderByDescending(c => c.ReturnedAt)
                .Take(10)
                .ToListAsync(),
            MaintenanceLogs = await _context.MaintenanceLogs
                .Include(m => m.Asset)
                .OrderBy(m => m.CompletedAt.HasValue)
                .ThenByDescending(m => m.ReportedAt)
                .ToListAsync()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReservation(int assetId, int userAccountId, DateTime startTime, DateTime endTime, string purpose)
    {
        var reservation = new Reservation
        {
            AssetId = assetId,
            UserAccountId = userAccountId,
            StartTime = startTime,
            EndTime = endTime,
            Purpose = purpose ?? string.Empty
        };

        var result = await _policyService.CreateReservationAsync(reservation);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelReservation(int id)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Asset)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation != null && reservation.Status == ReservationStatus.Confirmed)
        {
            reservation.Status = ReservationStatus.Cancelled;
            if (reservation.Asset != null && reservation.Asset.Status == AssetStatus.Reserved)
            {
                var stillReserved = await _context.Reservations
                    .AnyAsync(r => r.AssetId == reservation.AssetId && r.Id != id && r.Status == ReservationStatus.Confirmed);
                if (!stillReserved)
                {
                    reservation.Asset.Status = AssetStatus.Available;
                }
            }
            await _context.SaveChangesAsync();
            TempData["Success"] = "Reservation cancelled and asset status updated.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(int reservationId, string conditionNotes)
    {
        var result = await _policyService.CheckOutReservationAsync(reservationId, conditionNotes);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int custodyLogId, string returnCondition, bool requiresMaintenance = false)
    {
        var result = await _policyService.CheckInAssetAsync(custodyLogId, returnCondition, requiresMaintenance);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunOverdueEscalation()
    {
        var count = await _policyService.RunOverdueEscalationAsync();
        TempData["Success"] = count > 0
            ? $"Overdue escalation completed: {count} account(s) placed on hold with accrued late fees."
            : "Overdue scan completed: no new escalations required.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearUserHold(int userId)
    {
        var user = await _context.UserAccounts.FindAsync(userId);
        if (user != null)
        {
            user.HasAccountHold = false;
            user.UnpaidFees = 0m;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Cleared hold and settled fees for {user.FullName}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAsset(string name, string assetTag, string category, string description, decimal dailyLateFee)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(assetTag))
        {
            TempData["Error"] = "Asset name and unique tag are required.";
            return RedirectToAction(nameof(Index));
        }

        var exists = await _context.Assets.AnyAsync(a => a.AssetTag == assetTag.Trim().ToUpper());
        if (exists)
        {
            TempData["Error"] = $"Asset tag '{assetTag}' already exists.";
            return RedirectToAction(nameof(Index));
        }

        _context.Assets.Add(new Asset
        {
            Name = name.Trim(),
            AssetTag = assetTag.Trim().ToUpper(),
            Category = string.IsNullOrWhiteSpace(category) ? "General Equipment" : category.Trim(),
            Description = description?.Trim() ?? string.Empty,
            DailyLateFee = dailyLateFee > 0 ? dailyLateFee : 15m,
            Status = AssetStatus.Available
        });

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Added {name} ({assetTag.Trim().ToUpper()}) to catalog.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUser(string fullName, string email, string campusId, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(campusId))
        {
            TempData["Error"] = "Full name and Campus ID are required.";
            return RedirectToAction(nameof(Index));
        }

        var exists = await _context.UserAccounts.AnyAsync(u => u.CampusId == campusId.Trim().ToUpper());
        if (exists)
        {
            TempData["Error"] = $"Campus ID '{campusId}' is already registered.";
            return RedirectToAction(nameof(Index));
        }

        _context.UserAccounts.Add(new UserAccount
        {
            FullName = fullName.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? $"{campusId.Trim().ToLower()}@example.edu" : email.Trim(),
            CampusId = campusId.Trim().ToUpper(),
            Role = role
        });

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Registered {fullName} ({role}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveMaintenance(int maintenanceId, string resolutionNotes)
    {
        var ticket = await _context.MaintenanceLogs
            .Include(m => m.Asset)
            .FirstOrDefaultAsync(m => m.Id == maintenanceId);

        if (ticket != null && !ticket.IsResolved)
        {
            ticket.CompletedAt = DateTime.Now;
            ticket.ResolutionNotes = string.IsNullOrWhiteSpace(resolutionNotes) ? "Inspected, calibrated, and cleared for service." : resolutionNotes.Trim();

            if (ticket.Asset != null)
            {
                var otherOpenTickets = await _context.MaintenanceLogs
                    .AnyAsync(m => m.AssetId == ticket.AssetId && m.Id != maintenanceId && m.CompletedAt == null);
                if (!otherOpenTickets)
                {
                    ticket.Asset.Status = AssetStatus.Available;
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Maintenance ticket resolved and asset returned to Available status.";
        }

        return RedirectToAction(nameof(Index));
    }
}