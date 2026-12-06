using OrderProcessing.App;

namespace OrderProcessing.Tests;

// End-to-end tests: run the app on a real file and check the output and report.
public class AppRunnerTests
{
    // One good order and one bad order (no items).
    private const string ValidJson = """
        [
          { "orderId": "A1", "customerName": "Ama", "orderDate": "2026-11-02",
            "items": [ { "productName": "Rice", "quantity": 2, "unitPrice": 30 } ] },
          { "orderId": "A2", "customerName": "Kofi", "orderDate": "2026-11-02", "items": [] }
        ]
        """;

    [Theory]
    [InlineData("valid", AppRunner.Success, "Total revenue:    GHS 80.00")]
    [InlineData("missing", AppRunner.Failure, "Error: Input file not found")]
    [InlineData("invalid-json", AppRunner.Failure, "Error: The input file is not valid JSON")]
    [InlineData("wrong-args", AppRunner.Failure, "Usage:")]
    [InlineData("no-args", AppRunner.Success, "Total revenue:    GHS 80.00")]
    [InlineData("no-args-no-sln", AppRunner.Failure, "Error: could not find OrderProcessingEngine.sln")]
    public void Run_ReturnsExitCodeAndWritesExpectedOutput(string scenario, int expectedExitCode, string expectedConsoleText)
    {
        // Arrange: a temp folder, and an input file unless the scenario is "missing".
        using var temp = new TempFolder();
        string inputPath = temp.File("orders.json");
        string reportPath = temp.File("out/report.txt"); // "out" does not exist yet
        string[] args = [inputPath, reportPath];

        // The app is started from a deep build folder, like Visual Studio does.
        string currentFolder = temp.File("src/OrderProcessing.App/bin/Debug/net10.0");
        Directory.CreateDirectory(currentFolder);

        if (scenario == "valid") File.WriteAllText(inputPath, ValidJson);
        if (scenario == "invalid-json") File.WriteAllText(inputPath, "[ { oops");
        if (scenario == "wrong-args") args = [inputPath];

        // No arguments: the temp folder plays the project root with its samples folder.
        if (scenario.StartsWith("no-args"))
        {
            args = [];
            inputPath = temp.File("samples/orders.json");
            reportPath = temp.File("samples/report.txt");
            Directory.CreateDirectory(temp.File("samples"));
            File.WriteAllText(inputPath, ValidJson);

            // Only "no-args" has the .sln file that marks the root.
            if (scenario == "no-args") File.WriteAllText(temp.File(AppRunner.SolutionFileName), "");
        }

        // Capture what would have gone to the console.
        var console = new StringWriter();

        // Act
        int exitCode = new AppRunner(console).Run(args, currentFolder);

        // Assert: right exit code and message, and the report exists only on success.
        Assert.Equal(expectedExitCode, exitCode);
        Assert.Contains(expectedConsoleText, console.ToString());
        Assert.Equal(expectedExitCode == AppRunner.Success, File.Exists(reportPath));

        if (File.Exists(reportPath))
        {
            string report = File.ReadAllText(reportPath);
            Assert.Contains("SALES PER DAY", report);
            Assert.Contains("#2 A2 - Kofi: order has no items", report);
        }
    }
}
