using OrderProcessing.Core.Models;

namespace OrderProcessing.Core.Reporting;

// The headline numbers for a run.
public record ReportSummary(int OrdersRead, int OrdersProcessed, int OrdersSkipped, decimal TotalRevenue);

// How much one customer spent across all their processed orders.
public record CustomerTotal(string CustomerName, decimal TotalSpent, int OrderCount);

// How much was sold on one day.
public record DailySales(DateOnly Date, decimal Total, int OrderCount);

// Everything the report writer needs, built once by ReportBuilder.
public record OrderReport(
    ReportSummary Summary,
    IReadOnlyList<CustomerTotal> TopCustomers,
    IReadOnlyList<DailySales> SalesPerDay,
    IReadOnlyList<SkippedOrder> SkippedOrders,
    IReadOnlyList<ProcessedOrder> ProcessedOrders);
