using CAEPS.Models;
using Microsoft.EntityFrameworkCore;

namespace CAEPS.Data;

public class CAEPSDbContext : DbContext
{
    public CAEPSDbContext(DbContextOptions<CAEPSDbContext> options) : base(options)
    {
    }

    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<CustodyLog> CustodyLogs => Set<CustodyLog>();
    public DbSet<MaintenanceLog> MaintenanceLogs => Set<MaintenanceLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Asset>()
            .HasIndex(a => a.AssetTag)
            .IsUnique();

        modelBuilder.Entity<UserAccount>()
            .HasIndex(u => u.CampusId)
            .IsUnique();

        modelBuilder.Entity<Asset>().HasData(
            new Asset
            {
                Id = 1,
                Name = "Sony FX3 Cinema Camera Kit",
                AssetTag = "CAM-FX3-01",
                Category = "Cameras & Video",
                Description = "Full-frame cinema camera with 24-70mm f/2.8 lens and dual batteries.",
                Status = AssetStatus.Available,
                DailyLateFee = 25.00m
            },
            new Asset
            {
                Id = 2,
                Name = "MacBook Pro 16\" M3 Max Lab Unit",
                AssetTag = "LAP-MBP-04",
                Category = "Workstations",
                Description = "Mobile computing & ML testing workstation with 64GB RAM.",
                Status = AssetStatus.CheckedOut,
                DailyLateFee = 30.00m
            },
            new Asset
            {
                Id = 3,
                Name = "Tektronix MSO24 Mixed Domain Oscilloscope",
                AssetTag = "LAB-OSC-02",
                Category = "Electronics & Sensors",
                Description = "4-channel bench oscilloscope for embedded and mechatronics labs.",
                Status = AssetStatus.UnderMaintenance,
                DailyLateFee = 20.00m
            },
            new Asset
            {
                Id = 4,
                Name = "DJI Ronin RS4 Gimbal Stabilizer",
                AssetTag = "CAM-GIM-03",
                Category = "Cameras & Video",
                Description = "3-axis motorized camera stabilizer with carrying case.",
                Status = AssetStatus.Available,
                DailyLateFee = 15.00m
            }
        );

        var seedBase = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Local);

        modelBuilder.Entity<UserAccount>().HasData(
            new UserAccount
            {
                Id = 1,
                FullName = "Hisham El-Shiraida",
                Email = "hisham.el.shiraida@gmail.com",
                CampusId = "STU-991001",
                Role = UserRole.Student,
                HasAccountHold = false,
                UnpaidFees = 0m
            },
            new UserAccount
            {
                Id = 2,
                FullName = "Dr. Alaa Al-Shiraida",
                Email = "alaa.shiraida@example.edu",
                CampusId = "FAC-200104",
                Role = UserRole.Faculty,
                HasAccountHold = false,
                UnpaidFees = 0m
            },
            new UserAccount
            {
                Id = 3,
                FullName = "Jordan Patel",
                Email = "jordan.patel@example.edu",
                CampusId = "STU-991042",
                Role = UserRole.Student,
                HasAccountHold = true,
                UnpaidFees = 45.00m
            },
            new UserAccount
            {
                Id = 4,
                FullName = "Samira Haddad",
                Email = "samira.haddad@example.edu",
                CampusId = "STF-500112",
                Role = UserRole.LabStaff,
                HasAccountHold = false,
                UnpaidFees = 0m
            }
        );

        modelBuilder.Entity<CustodyLog>().HasData(
            new CustodyLog
            {
                Id = 1,
                AssetId = 2,
                UserAccountId = 3,
                CheckedOutAt = seedBase.AddDays(-5),
                DueAt = seedBase.AddDays(-2),
                ReturnedAt = null,
                CheckoutCondition = "Good - Charger & cable verified",
                ReturnCondition = null
            }
        );

        modelBuilder.Entity<MaintenanceLog>().HasData(
            new MaintenanceLog
            {
                Id = 1,
                AssetId = 3,
                IssueSummary = "Channel 2 probe attenuation calibration drift",
                ResolutionNotes = null,
                ReportedAt = seedBase.AddDays(-1),
                CompletedAt = null
            }
        );
    }
}