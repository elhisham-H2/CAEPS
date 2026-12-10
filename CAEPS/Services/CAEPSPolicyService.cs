using CAEPS.Data;
using CAEPS.Models;
using Microsoft.EntityFrameworkCore;

namespace CAEPS.Services;

public record PolicyResult(bool Success, string Message);

public class CAEPSPolicyService
{
    private readonly CAEPSDbContext _context;
    private static readonly TimeSpan TurnaroundBuffer = TimeSpan.FromHours(24);

    public CAEPSPolicyService(CAEPSDbContext context)
    {
        _context = context;
    }

    public async Task<PolicyResult> ValidateReservationAsync(int assetId, int userAccountId, DateTime startTime, DateTime endTime)
    {
        if (endTime <= startTime)
        {
            return new PolicyResult(false, "End time must be after the start time.");
        }

        var asset = await _context.Assets.FindAsync(assetId);
        if (asset == null)
        {
            return new PolicyResult(false, "Selected asset does not exist.");
        }

        if (asset.Status == AssetStatus.UnderMaintenance)
        {
            return new PolicyResult(false, $"{asset.Name} ({asset.AssetTag}) is currently under maintenance and unavailable for booking.");
        }

        var user = await _context.UserAccounts.FindAsync(userAccountId);
        if (user == null)
        {
            return new PolicyResult(false, "Selected user account does not exist.");
        }

        if (user.HasAccountHold)
        {
            return new PolicyResult(false, $"Account hold active for {user.FullName}. Clear holds before reserving equipment.");
        }

        if (user.UnpaidFees > 0)
        {
            return new PolicyResult(false, $"{user.FullName} has ${user.UnpaidFees:F2} in unpaid late fees. Balance must be $0.00 to reserve.");
        }

        var hasOverdue = await _context.CustodyLogs
            .AnyAsync(c => c.UserAccountId == userAccountId && c.ReturnedAt == null && c.DueAt < DateTime.Now);
        if (hasOverdue)
        {
            return new PolicyResult(false, $"{user.FullName} currently has overdue equipment that must be returned first.");
        }

        var activeReservationsCount = await _context.Reservations
            .CountAsync(r => r.UserAccountId == userAccountId &&
                             (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.CheckedOut));
        var activeDirectLoansCount = await _context.CustodyLogs
            .CountAsync(c => c.UserAccountId == userAccountId && c.ReturnedAt == null && c.ReservationId == null);

        if (activeReservationsCount + activeDirectLoansCount >= user.MaxActiveLoans)
        {
            return new PolicyResult(false, $"{user.Role} borrowing limit reached ({user.MaxActiveLoans} active items max for {user.FullName}).");
        }

        var bufferedStart = startTime.Subtract(TurnaroundBuffer);
        var bufferedEnd = endTime.Add(TurnaroundBuffer);

        var hasReservationConflict = await _context.Reservations
            .AnyAsync(r => r.AssetId == assetId &&
                           (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.CheckedOut) &&
                           r.StartTime < bufferedEnd &&
                           r.EndTime > bufferedStart);

        if (hasReservationConflict)
        {
            return new PolicyResult(false, $"Schedule conflict: {asset.Name} is booked or within the mandatory 24-hour turnaround buffer window.");
        }

        var hasActiveLoanConflict = await _context.CustodyLogs
            .AnyAsync(c => c.AssetId == assetId &&
                           c.ReturnedAt == null &&
                           c.CheckedOutAt < bufferedEnd &&
                           c.DueAt > bufferedStart);

        if (hasActiveLoanConflict)
        {
            return new PolicyResult(false, $"Schedule conflict: {asset.Name} is currently checked out during or within 24 hours of your requested window.");
        }

        return new PolicyResult(true, "Reservation passes all availability, 24-hour buffer, and user privilege checks.");
    }

    public async Task<PolicyResult> CreateReservationAsync(Reservation reservation)
    {
        var validation = await ValidateReservationAsync(
            reservation.AssetId,
            reservation.UserAccountId,
            reservation.StartTime,
            reservation.EndTime);

        if (!validation.Success)
        {
            return validation;
        }

        reservation.Status = ReservationStatus.Confirmed;
        _context.Reservations.Add(reservation);

        var asset = await _context.Assets.FindAsync(reservation.AssetId);
        if (asset != null && asset.Status == AssetStatus.Available && reservation.StartTime <= DateTime.Now.AddHours(24))
        {
            asset.Status = AssetStatus.Reserved;
        }

        await _context.SaveChangesAsync();
        return new PolicyResult(true, "Reservation confirmed and logged.");
    }

    public async Task<PolicyResult> CheckOutReservationAsync(int reservationId, string conditionNotes)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Asset)
            .Include(r => r.UserAccount)
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (reservation == null || reservation.Asset == null || reservation.UserAccount == null)
        {
            return new PolicyResult(false, "Reservation record not found.");
        }

        if (reservation.Status != ReservationStatus.Confirmed)
        {
            return new PolicyResult(false, "Only confirmed reservations can be checked out.");
        }

        if (reservation.Asset.Status == AssetStatus.CheckedOut || reservation.Asset.Status == AssetStatus.UnderMaintenance)
        {
            return new PolicyResult(false, $"Asset is currently {reservation.Asset.Status} and cannot be released.");
        }

        reservation.Status = ReservationStatus.CheckedOut;
        reservation.Asset.Status = AssetStatus.CheckedOut;

        var custodyLog = new CustodyLog
        {
            AssetId = reservation.AssetId,
            UserAccountId = reservation.UserAccountId,
            ReservationId = reservation.Id,
            CheckedOutAt = DateTime.Now,
            DueAt = reservation.EndTime,
            CheckoutCondition = string.IsNullOrWhiteSpace(conditionNotes) ? "Good - Inspected at desk" : conditionNotes
        };

        _context.CustodyLogs.Add(custodyLog);
        await _context.SaveChangesAsync();

        return new PolicyResult(true, $"{reservation.Asset.Name} checked out to {reservation.UserAccount.FullName}.");
    }

    public async Task<PolicyResult> CheckInAssetAsync(int custodyLogId, string returnCondition, bool requiresMaintenance)
    {
        var log = await _context.CustodyLogs
            .Include(c => c.Asset)
            .Include(c => c.UserAccount)
            .Include(c => c.Reservation)
            .FirstOrDefaultAsync(c => c.Id == custodyLogId);

        if (log == null || log.Asset == null || log.UserAccount == null)
        {
            return new PolicyResult(false, "Custody log not found.");
        }

        if (log.ReturnedAt != null)
        {
            return new PolicyResult(false, "This item has already been returned.");
        }

        log.ReturnedAt = DateTime.Now;
        log.ReturnCondition = string.IsNullOrWhiteSpace(returnCondition) ? "Returned in good condition" : returnCondition;

        if (log.Reservation != null)
        {
            log.Reservation.Status = ReservationStatus.Completed;
        }

        if (requiresMaintenance)
        {
            log.Asset.Status = AssetStatus.UnderMaintenance;
            _context.MaintenanceLogs.Add(new MaintenanceLog
            {
                AssetId = log.AssetId,
                IssueSummary = $"Flagged during check-in: {log.ReturnCondition}",
                ReportedAt = DateTime.Now
            });
        }
        else
        {
            var hasUpcomingReservation = await _context.Reservations
                .AnyAsync(r => r.AssetId == log.AssetId && r.Status == ReservationStatus.Confirmed);
            log.Asset.Status = hasUpcomingReservation ? AssetStatus.Reserved : AssetStatus.Available;
        }

        await _context.SaveChangesAsync();
        return new PolicyResult(true, $"{log.Asset.Name} checked in successfully.");
    }

    public async Task<int> RunOverdueEscalationAsync()
    {
        var overdueLogs = await _context.CustodyLogs
            .Include(c => c.Asset)
            .Include(c => c.UserAccount)
            .Where(c => c.ReturnedAt == null && c.DueAt < DateTime.Now)
            .ToListAsync();

        int escalatedCount = 0;

        foreach (var log in overdueLogs)
        {
            if (log.UserAccount == null || log.Asset == null)
            {
                continue;
            }

            var overdueDays = Math.Max(1, (int)Math.Ceiling((DateTime.Now - log.DueAt).TotalDays));
            var expectedFee = overdueDays * log.Asset.DailyLateFee;

            if (!log.UserAccount.HasAccountHold || log.UserAccount.UnpaidFees < expectedFee)
            {
                log.UserAccount.HasAccountHold = true;
                log.UserAccount.UnpaidFees = Math.Max(log.UserAccount.UnpaidFees, expectedFee);
                escalatedCount++;
            }
        }

        if (escalatedCount > 0)
        {
            await _context.SaveChangesAsync();
        }

        return escalatedCount;
    }
}