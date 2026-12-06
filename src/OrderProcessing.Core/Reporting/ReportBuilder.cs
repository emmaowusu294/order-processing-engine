using OrderProcessing.Core.Models;

namespace OrderProcessing.Core.Reporting;

// Builds the reports from processing results using LINQ.
public class ReportBuilder
{
    // How many customers appear in the "top customers" report.
    public const int TopCustomerCount = 3;

    // Builds every report in one go.
    public OrderReport Build(ProcessingResult result)
    {
        return new OrderReport(
            BuildSummary(result),
            BuildTopCustomers(result.Processed),
            BuildSalesPerDay(result.Processed),
            BuildSkippedList(result.Skipped),
            result.Processed);
    }

    // Counts and total revenue (final totals, so delivery fees are included).
    public ReportSummary BuildSummary(ProcessingResult result)
    {
        return new ReportSummary(
            OrdersRead: result.OrdersRead,
            OrdersProcessed: result.Processed.Count,
            OrdersSkipped: result.Skipped.Count,
            TotalRevenue: result.Processed.Sum(order => order.FinalTotal));
    }

    // The customers who spent the most, biggest first.
    public IReadOnlyList<CustomerTotal> BuildTopCustomers(IEnumerable<ProcessedOrder> orders)
    {
        return orders
            // Group by name, ignoring case, so "ama mensah" and "Ama Mensah" are one customer.
            .GroupBy(order => order.CustomerName, StringComparer.OrdinalIgnoreCase)
            // Turn each group into one total, using the first spelling we saw.
            .Select(group => new CustomerTotal(
                group.First().CustomerName,
                group.Sum(order => order.FinalTotal),
                group.Count()))
            // Biggest spender first; ties are broken alphabetically so the output is stable.
            .OrderByDescending(customer => customer.TotalSpent)
            .ThenBy(customer => customer.CustomerName, StringComparer.OrdinalIgnoreCase)
            // Keep only the top few.
            .Take(TopCustomerCount)
            .ToList();
    }

    // Total sales for each day, earliest day first.
    public IReadOnlyList<DailySales> BuildSalesPerDay(IEnumerable<ProcessedOrder> orders)
    {
        return orders
            .GroupBy(order => order.OrderDate)
            .Select(group => new DailySales(group.Key, group.Sum(order => order.FinalTotal), group.Count()))
            .OrderBy(day => day.Date)
            .ToList();
    }

    // Skipped orders in the same order they appeared in the file.
    public IReadOnlyList<SkippedOrder> BuildSkippedList(IEnumerable<SkippedOrder> skipped)
    {
        return skipped
            .OrderBy(order => order.Position)
            .ToList();
    }
}
