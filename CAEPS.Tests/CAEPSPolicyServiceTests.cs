using CAEPS.Data;
using CAEPS.Models;
using CAEPS.Services;
using Microsoft.EntityFrameworkCore;

namespace CAEPS.Tests;

[TestClass]
public sealed class CAEPSPolicyServiceTests
{
    private static CAEPSDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<CAEPSDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new CAEPSDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    [TestMethod]
    public async Task CreateReservation_Enforces24HourTurnaroundBuffer()
    {
        using var context = CreateInMemoryContext();
        var service = new CAEPSPolicyService(context);

        var start1 = DateTime.Now.AddDays(3);
        var end1 = start1.AddDays(2);

        var first = await service.CreateReservationAsync(new Reservation
        {
            AssetId = 1,
            UserAccountId = 1,
            StartTime = start1,
            EndTime = end1,
            Purpose = "First Booking"
        });
        Assert.IsTrue(first.Success);

        var tooCloseStart = end1.AddHours(12);
        var tooCloseEnd = tooCloseStart.AddDays(1);

        var blocked = await service.CreateReservationAsync(new Reservation
        {
            AssetId = 1,
            UserAccountId = 2,
            StartTime = tooCloseStart,
            EndTime = tooCloseEnd,
            Purpose = "Inside 24h Buffer"
        });
        Assert.IsFalse(blocked.Success);

        var validAfterBuffer = await service.CreateReservationAsync(new Reservation
        {
            AssetId = 1,
            UserAccountId = 2,
            StartTime = end1.AddHours(25),
            EndTime = end1.AddHours(49),
            Purpose = "After 24h Buffer"
        });
        Assert.IsTrue(validAfterBuffer.Success);
    }

    [TestMethod]
    public async Task CreateReservation_BlocksUserWithAccountHoldOrUnpaidFees()
    {
        using var context = CreateInMemoryContext();
        var service = new CAEPSPolicyService(context);

        var start = DateTime.Now.AddDays(5);
        var end = start.AddDays(1);

        var result = await service.CreateReservationAsync(new Reservation
        {
            AssetId = 4,
            UserAccountId = 3,
            StartTime = start,
            EndTime = end,
            Purpose = "Held Account Attempt"
        });

        Assert.IsFalse(result.Success);
    }

    [TestMethod]
    public async Task CreateReservation_EnforcesStudentTwoItemLimit()
    {
        using var context = CreateInMemoryContext();
        var service = new CAEPSPolicyService(context);

        var baseTime = DateTime.Now.AddDays(4);

        var r1 = await service.CreateReservationAsync(new Reservation
        {
            AssetId = 1,
            UserAccountId = 1,
            StartTime = baseTime,
            EndTime = baseTime.AddDays(1),
            Purpose = "Item 1"
        });
        Assert.IsTrue(r1.Success);

        var r2 = await service.CreateReservationAsync(new Reservation
        {
            AssetId = 4,
            UserAccountId = 1,
            StartTime = baseTime,
            EndTime = baseTime.AddDays(1),
            Purpose = "Item 2"
        });
        Assert.IsTrue(r2.Success);

        context.Assets.Add(new Asset
        {
            Id = 99,
            Name = "Extra Mic Kit",
            AssetTag = "AUD-MIC-99",
            Category = "Audio",
            Status = AssetStatus.Available
        });
        await context.SaveChangesAsync();

        var r3 = await service.CreateReservationAsync(new Reservation
        {
            AssetId = 99,
            UserAccountId = 1,
            StartTime = baseTime,
            EndTime = baseTime.AddDays(1),
            Purpose = "Item 3 Exceeds Student Limit"
        });
        Assert.IsFalse(r3.Success);
    }

    [TestMethod]
    public async Task RunOverdueEscalation_AppliesAccountHoldAndAccruesFees()
    {
        using var context = CreateInMemoryContext();
        var service = new CAEPSPolicyService(context);

        var user = await context.UserAccounts.FindAsync(1);
        Assert.IsNotNull(user);
        Assert.IsFalse(user.HasAccountHold);

        context.CustodyLogs.Add(new CustodyLog
        {
            AssetId = 1,
            UserAccountId = 1,
            CheckedOutAt = DateTime.Now.AddDays(-4),
            DueAt = DateTime.Now.AddDays(-2),
            ReturnedAt = null
        });
        await context.SaveChangesAsync();

        var escalated = await service.RunOverdueEscalationAsync();
        Assert.IsGreaterThanOrEqualTo(1, escalated);

        var updatedUser = await context.UserAccounts.FindAsync(1);
        Assert.IsNotNull(updatedUser);
        Assert.IsTrue(updatedUser.HasAccountHold);
        Assert.IsGreaterThanOrEqualTo(50.00m, updatedUser.UnpaidFees);
    }
}