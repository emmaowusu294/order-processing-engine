using OrderProcessing.Core.Models;
using OrderProcessing.Core.Pricing;
using OrderProcessing.Core.Processing;
using OrderProcessing.Core.Validation;

namespace OrderProcessing.Tests;

// Tests that the processor keeps going past bad orders and handles duplicate ids.
public class OrderProcessorTests
{
    [Fact]
    public void Process_SkipsBadAndDuplicateOrdersButProcessesTheRest()
    {
        // Arrange: good, bad (no name), duplicate of the first, good.
        Order first = TestData.ValidOrder("A", position: 1);
        Order noName = TestData.ValidOrder("B", position: 2);
        noName.CustomerName = null;
        Order duplicate = TestData.ValidOrder("A", position: 3);
        Order last = TestData.ValidOrder("C", position: 4);

        var processor = new OrderProcessor(new OrderValidator(), PricingEngine.CreateDefault());

        // Act
        ProcessingResult result = processor.Process(new[] { first, noName, duplicate, last });

        // Assert: the first "A" wins, the later "A" is a duplicate, and "C" still gets processed.
        Assert.Equal(4, result.OrdersRead);
        Assert.Equal(new[] { "A", "C" }, result.Processed.Select(o => o.OrderId));
        Assert.Equal(new[] { 2, 3 }, result.Skipped.Select(s => s.Position));
        Assert.Contains("customer name is missing or empty", result.Skipped[0].Reasons);
        Assert.Contains("duplicate order id 'A'", result.Skipped[1].Reasons);
    }
}
