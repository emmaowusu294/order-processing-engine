using OrderProcessing.Core.Models;
using OrderProcessing.Core.Pricing;
using OrderProcessing.Core.Processing;
using OrderProcessing.Core.Reading;
using OrderProcessing.Core.Reporting;
using OrderProcessing.Core.Validation;

namespace OrderProcessing.App;

// Runs the whole program once: read, process, report.
// Output goes to the TextWriter we are given, so tests can capture it.
public class AppRunner
{
    // With no arguments we look for this file to find the project root.
    public const string SolutionFileName = "OrderProcessingEngine.sln";

    // Used when the program is started with no arguments (inside the project root).
    public const string SamplesFolder = "samples";
    public const string DefaultInputFile = "orders.json";
    public const string DefaultReportFile = "report.txt";

    // Exit codes: 0 means success, 1 means something went wrong.
    public const int Success = 0;
    public const int Failure = 1;

    // Shown when the arguments do not make sense.
    public const string Usage =
        "Usage: dotnet run --project src/OrderProcessing.App -- <input.json> <report.txt>\n" +
        "       (no arguments uses samples/orders.json and samples/report.txt)";

    private readonly TextWriter _output;

    // Remembers where to send messages.
    public AppRunner(TextWriter output)
    {
        _output = output;
    }

    // Works out the file paths from the command line, then runs.
    // currentFolder is where the program was started (e.g. bin/Debug/net10.0 in Visual Studio).
    public int Run(string[] args, string currentFolder)
    {
        // Two arguments: use them exactly as given.
        if (args.Length == 2)
        {
            return Run(args[0], args[1]);
        }

        // Anything other than 0 or 2 arguments: explain how to run the app.
        if (args.Length != 0)
        {
            _output.WriteLine(Usage);
            return Failure;
        }

        // No arguments: use the sample files in the project root.
        string? root = FindProjectRoot(currentFolder);
        if (root is null)
        {
            _output.WriteLine($"Error: could not find {SolutionFileName} in {currentFolder} or any folder above it.");
            _output.WriteLine("Run the app from inside the project folder, or give the file paths:");
            _output.WriteLine(Usage);
            return Failure;
        }

        string inputPath = Path.Combine(root, SamplesFolder, DefaultInputFile);
        string reportPath = Path.Combine(root, SamplesFolder, DefaultReportFile);
        return Run(inputPath, reportPath);
    }

    // Walks up from startFolder until it finds the folder holding the .sln file.
    // Returns null if it reaches the top of the drive without finding it.
    public static string? FindProjectRoot(string startFolder)
    {
        var folder = new DirectoryInfo(Path.GetFullPath(startFolder));
        while (folder is not null)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
            {
                return folder.FullName;
            }

            folder = folder.Parent;
        }

        return null;
    }

    // Does the real work and returns an exit code.
    public int Run(string inputPath, string reportPath)
    {
        // 1. Read the file. A missing or broken file stops the run with a clear message.
        IReadOnlyList<Order> orders;
        try
        {
            orders = new OrderReader().ReadFile(inputPath);
        }
        catch (OrderFileException ex)
        {
            _output.WriteLine($"Error: {ex.Message}");
            return Failure;
        }

        // 2. Validate and price every order. Bad orders are skipped, not fatal.
        var processor = new OrderProcessor(new OrderValidator(), PricingEngine.CreateDefault());
        ProcessingResult result = processor.Process(orders);

        // 3. Build the LINQ reports.
        OrderReport report = new ReportBuilder().Build(result);
        var writer = new ReportWriter();

        // 4. Save the full report to the file.
        try
        {
            SaveReport(report, writer, reportPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _output.WriteLine($"Error: could not write report to {reportPath}: {ex.Message}");
            return Failure;
        }

        // 5. Print the short summary to the console.
        writer.WriteSummary(report, _output);
        _output.WriteLine($"Full report saved to {reportPath}");
        return Success;
    }

    // Writes the full report to disk, creating the folder if needed.
    private static void SaveReport(OrderReport report, ReportWriter writer, string reportPath)
    {
        string? folder = Path.GetDirectoryName(Path.GetFullPath(reportPath));
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        // 'using' makes sure the file is closed even if writing fails.
        using var file = new StreamWriter(reportPath);
        writer.WriteFullReport(report, file);
    }
}
