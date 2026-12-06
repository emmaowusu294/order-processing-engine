namespace OrderProcessing.Core.Models;

// An order that was not processed, plus every reason it was rejected.
public record SkippedOrder(int Position, string? OrderId, string? CustomerName, IReadOnlyList<string> Reasons)
{
    // All reasons joined into one readable line.
    public string ReasonText => string.Join("; ", Reasons);
}
