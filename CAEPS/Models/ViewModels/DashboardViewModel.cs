using CAEPS.Models;

namespace CAEPS.Models.ViewModels;

public class DashboardViewModel
{
    public List<Asset> Assets { get; set; } = new();
    public List<UserAccount> Users { get; set; } = new();
    public List<Reservation> Reservations { get; set; } = new();
    public List<CustodyLog> ActiveCustodyLogs { get; set; } = new();
    public List<CustodyLog> ReturnedCustodyLogs { get; set; } = new();
    public List<MaintenanceLog> MaintenanceLogs { get; set; } = new();

    public int AvailableAssetsCount => Assets.Count(a => a.Status == AssetStatus.Available);
    public int CheckedOutAssetsCount => Assets.Count(a => a.Status == AssetStatus.CheckedOut);
    public int MaintenanceAssetsCount => Assets.Count(a => a.Status == AssetStatus.UnderMaintenance);
    public int OverdueLoansCount => ActiveCustodyLogs.Count(c => c.IsOverdue);
}