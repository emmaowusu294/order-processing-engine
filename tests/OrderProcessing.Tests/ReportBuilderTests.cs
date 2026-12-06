using OrderProcessing.Core.Models;
using OrderProcessing.Core.Reporting;
using static OrderProcessing.Tests.TestData;

namespace OrderProcessing.Tests;

// Tests for each LINQ report.
public class ReportBuilderTests
{
    private static readonly DateOnly Day2 = new(2026, 11, 3);
    private static readonly DateOnly Day3 = new(2026, 11, 4);

    private readonly ReportBuilder _builder = new();

    [Fact]
    public void BuildSummary_CountsOrdersAndAddsFinalTotalsIncludingFees()
    {
        var result = new ProcessingResult
        {
            OrdersRead = 3,
            Processed = new[]
            {
                Processed("A", "Ama", Day1, 100.50m),
                Processed("B", "Kofi", Day1, 60.25m, fee: 20m), // revenue includes the delivery fee
            },
            Skipped = new[] { new SkippedOrder(3, "C", "Yaa", new[] { "order has no items" }) },
        };

        ReportSummary summary = _builder.BuildSummary(result);

        Assert.Equal(new ReportSummary(3, 2, 1, 180.75m), summary);
    }

    [Fact]
    public void BuildTopCustomers_ReturnsTopThreeBySpendIgnoringNameCase()
    {
        var orders = new[]
        {
            Processed("1", "Ama Mensah", Day1, 100m),
            Processed("2", "ama mensah", Day2, 150m), // same customer, different case -> 250 total
            Processed("3", "Kofi Asante", Day1, 300m),
            Processed("4", "Yaa Darko", Day1, 50m),
            Processed("5", "Efua Owusu", Day3, 200m),
            Processed("6", "Kwame Boateng", Day3, 200m), // ties with Efua; Efua comes first alphabetically
        };

        IReadOnlyList<CustomerTotal> top = _builder.BuildTopCustomers(orders);

        Assert.Equal(
            new[]
            {
                new CustomerTotal("Kofi Asante", 300m, 1),
                new CustomerTotal("Ama Mensah", 250m, 2),
                new CustomerTotal("Efua Owusu", 200m, 1),
            },
            top);
    }

    [Fact]
    public void BuildSalesPerDay_GroupsByDateAndSortsEarliestFirst()
    {
        // Orders are deliberately out of date order.
        var orders = new[]
        {
            Processed("1", "Ama", Day3, 10m),
            Processed("2", "Kofi", Day1, 20m),
            Processed("3", "Yaa", Day3, 5.55m),
            Processed("4", "Efua", Day2, 7m),
        };

        IReadOnlyList<DailySales> days = _builder.BuildSalesPerDay(orders);

        Assert.Equal(
            new[]
            {
                new DailySales(Day1, 20m, 1),
                new DailySales(Day2, 7m, 1),
                new DailySales(Day3, 15.55m, 2),
            },
            days);
    }

    [Fact]
    public void BuildSkippedList_KeepsEveryReasonInFileOrder()
    {
        var skipped = new[]
        {
            new SkippedOrder(7, "G", "Yaa", new[] { "order has no items" }),
            new SkippedOrder(2, null, null, new[] { "order id is missing", "customer name is missing or empty" }),
        };

        IReadOnlyList<SkippedOrder> list = _builder.BuildSkippedList(skipped);

        Assert.Equal(new[] { 2, 7 }, list.Select(s => s.Position));
        Assert.Equal("order id is missing; customer name is missing or empty", list[0].ReasonText);
    }
}
