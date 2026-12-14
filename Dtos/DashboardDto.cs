namespace ContosoPizza.Dtos;

public sealed record LowStockAlertDto(string Name, decimal Stock, decimal Threshold, string Status);

public sealed record DashboardDto(
    int TotalPizzas,
    int TotalOrders,
    decimal TotalRevenue,
    int PendingOrders,
    IReadOnlyList<LowStockAlertDto> LowStockAlerts);
