namespace ContosoPizza.Dtos;

public sealed record DailySalesDto(DateOnly Date, int Orders, decimal Revenue);

public sealed record PopularPizzaReportDto(string PizzaName, int QuantitySold, decimal Revenue);

public sealed record RevenueSummaryDto(int OrderCount, decimal TotalRevenue, decimal AverageOrderValue, int CancelledCount);
