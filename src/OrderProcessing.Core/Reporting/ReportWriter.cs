using System.Globalization;
using OrderProcessing.Core.Models;

namespace OrderProcessing.Core.Reporting;

// Turns an OrderReport into plain text. It writes to any TextWriter,
// so the same code can write to the console, a file, or a string in a test.
public class ReportWriter
{
    // All numbers and dates are formatted the same way on every computer.
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    // The short version shown on the console.
    public void WriteSummary(OrderReport report, TextWriter writer)
    {
        WriteSummarySection(report.Summary, writer);
        WriteTopCustomers(report.TopCustomers, writer);
    }

    // The full version saved to the report file.
    public void WriteFullReport(OrderReport report, TextWriter writer)
    {
        writer.WriteLine("ORDER PROCESSING REPORT");
        writer.WriteLine(new string('=', 60));
        writer.WriteLine();

        WriteSummarySection(report.Summary, writer);
        WriteTopCustomers(report.TopCustomers, writer);
        WriteSalesPerDay(report.SalesPerDay, writer);
        WriteProcessedOrders(report.ProcessedOrders, writer);
        WriteSkippedOrders(report.SkippedOrders, writer);
    }

    // Formats money for display. This is the only place values are rounded (to 2 places).
    public static string Money(decimal amount)
    {
        string number = Math.Abs(amount).ToString("N2", Invariant);
        return amount < 0 ? $"-GHS {number}" : $"GHS {number}";
    }

    // Counts and total revenue.
    private static void WriteSummarySection(ReportSummary summary, TextWriter writer)
    {
        WriteHeading("SUMMARY", writer);
        Line(writer, $"Orders read:      {summary.OrdersRead}");
        Line(writer, $"Orders processed: {summary.OrdersProcessed}");
        Line(writer, $"Orders skipped:   {summary.OrdersSkipped}");
        Line(writer, $"Total revenue:    {Money(summary.TotalRevenue)}");
        writer.WriteLine();
    }

    // The top customers, numbered 1, 2, 3.
    private static void WriteTopCustomers(IReadOnlyList<CustomerTotal> customers, TextWriter writer)
    {
        WriteHeading($"TOP {ReportBuilder.TopCustomerCount} CUSTOMERS BY TOTAL SPENT", writer);

        if (customers.Count == 0)
        {
            writer.WriteLine("(no processed orders)");
        }

        int rank = 1;
        foreach (CustomerTotal customer in customers)
        {
            // ",-20" pads to 20 characters (left aligned), ",14" pads to 14 (right aligned).
            Line(writer, $"{rank}. {customer.CustomerName,-20} {Money(customer.TotalSpent),14}  ({OrderCount(customer.OrderCount)})");
            rank++;
        }

        writer.WriteLine();
    }

    // One line per day.
    private static void WriteSalesPerDay(IReadOnlyList<DailySales> days, TextWriter writer)
    {
        WriteHeading("SALES PER DAY", writer);

        if (days.Count == 0)
        {
            writer.WriteLine("(no processed orders)");
        }

        foreach (DailySales day in days)
        {
            string date = day.Date.ToString("yyyy-MM-dd", Invariant);
            Line(writer, $"{date}  {Money(day.Total),14}  ({OrderCount(day.OrderCount)})");
        }

        writer.WriteLine();
    }

    // Every processed order with its lines, discounts, fees and final total.
    private static void WriteProcessedOrders(IReadOnlyList<ProcessedOrder> orders, TextWriter writer)
    {
        WriteHeading("PROCESSED ORDERS", writer);

        foreach (ProcessedOrder order in orders)
        {
            string date = order.OrderDate.ToString("yyyy-MM-dd", Invariant);
            Line(writer, $"{order.OrderId} | {order.CustomerName} | {date}");

            // The order lines.
            foreach (OrderItem item in order.Items)
            {
                Line(writer, $"    {item.ProductName,-24} {item.Quantity,4} x {Money(item.UnitPrice ?? 0m),12} = {Money(item.LineTotal),14}");
            }

            // The money breakdown.
            Line(writer, $"    {"Subtotal",-46} {Money(order.Subtotal),14}");
            foreach (PriceAdjustment adjustment in order.Adjustments)
            {
                Line(writer, $"    {adjustment.Description,-46} {Money(adjustment.Amount),14}");
            }
            Line(writer, $"    {"Final total",-46} {Money(order.FinalTotal),14}");
            writer.WriteLine();
        }
    }

    // Every skipped order with all of its reasons.
    private static void WriteSkippedOrders(IReadOnlyList<SkippedOrder> skipped, TextWriter writer)
    {
        WriteHeading("SKIPPED ORDERS", writer);

        if (skipped.Count == 0)
        {
            writer.WriteLine("(none)");
        }

        foreach (SkippedOrder order in skipped)
        {
            // Show placeholders when the id or name was the problem.
            string id = order.OrderId ?? "(no id)";
            string name = string.IsNullOrWhiteSpace(order.CustomerName) ? "(no name)" : order.CustomerName.Trim();
            Line(writer, $"#{order.Position} {id} - {name}: {order.ReasonText}");
        }

        writer.WriteLine();
    }

    // Writes one interpolated line using the invariant culture for every number in it.
    private static void Line(TextWriter writer, FormattableString text)
    {
        writer.WriteLine(FormattableString.Invariant(text));
    }

    // "1 order" or "3 orders".
    private static string OrderCount(int count)
    {
        return count == 1 ? "1 order" : $"{count} orders";
    }

    // A title with a dashed underline.
    private static void WriteHeading(string title, TextWriter writer)
    {
        writer.WriteLine(title);
        writer.WriteLine(new string('-', title.Length));
    }
}
