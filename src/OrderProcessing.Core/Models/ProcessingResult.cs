namespace OrderProcessing.Core.Models;

// Everything that came out of processing one input file.
public class ProcessingResult
{
    // How many orders were found in the file (good and bad).
    public int OrdersRead { get; init; }

    // Orders that passed validation and were priced.
    public IReadOnlyList<ProcessedOrder> Processed { get; init; } = new List<ProcessedOrder>();

    // Orders that failed validation, with their reasons.
    public IReadOnlyList<SkippedOrder> Skipped { get; init; } = new List<SkippedOrder>();
}
