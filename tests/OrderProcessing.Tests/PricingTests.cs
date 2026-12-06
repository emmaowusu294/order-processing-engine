using OrderProcessing.Core.Pricing;

namespace OrderProcessing.Tests;

// Tests for each pricing rule on its own, and for the engine running them in order.
// InlineData cannot hold decimals, so money is passed as double and converted.
public class PricingTests
{
    [Theory]
    [InlineData(9, 10.00, 0.00)]    // just under bulk: no discount
    [InlineData(10, 10.00, 5.00)]   // exactly 10: 5% of 100
    [InlineData(20, 2.50, 2.50)]    // 5% of 50
    public void BulkDiscountRule_GivesFivePercentOnLinesWithTenOrMore(int quantity, double unitPrice, double expectedDiscount)
    {
        // Arrange: one order line with the given quantity.
        var context = new PricingContext(TestData.OrderWithLine(quantity, (decimal)unitPrice));

        // Act
        new BulkDiscountRule().Apply(context);

        // Assert: the total discount matches (negative amounts are discounts).
        Assert.Equal((decimal)expectedDiscount, -context.Adjustments.Sum(a => a.Amount));
    }

    [Theory]
    [InlineData(500.00, 0.00)]      // exactly 500 is not "over" 500
    [InlineData(500.01, 50.001)]    // just over: 10%, not rounded inside the engine
    [InlineData(1000.00, 100.00)]
    public void BigOrderDiscountRule_GivesTenPercentWhenOver500(double subtotal, double expectedDiscount)
    {
        var context = new PricingContext(TestData.OrderWithLine(1, (decimal)subtotal));

        new BigOrderDiscountRule().Apply(context);

        Assert.Equal((decimal)expectedDiscount, -context.Adjustments.Sum(a => a.Amount));
    }

    [Theory]
    [InlineData(99.99, 20.00)]      // just under 100: fee applies
    [InlineData(100.00, 0.00)]      // exactly 100: no fee
    [InlineData(250.00, 0.00)]
    public void DeliveryFeeRule_AddsTwentyWhenUnder100(double subtotal, double expectedFee)
    {
        var context = new PricingContext(TestData.OrderWithLine(1, (decimal)subtotal));

        new DeliveryFeeRule().Apply(context);

        Assert.Equal((decimal)expectedFee, context.Adjustments.Sum(a => a.Amount));
    }

    [Theory]
    [InlineData(10, 52.00, 494.00)]  // 520 - 26 bulk = 494, now NOT over 500, so no big-order discount
    [InlineData(1, 600.00, 540.00)]  // big-order discount only
    [InlineData(2, 30.00, 80.00)]    // 60 + 20 delivery
    [InlineData(10, 10.00, 115.00)]  // 100 - 5 bulk = 95, now under 100, so + 20 delivery
    [InlineData(12, 50.00, 513.00)]  // 600 - 30 bulk = 570, - 57 big order = 513
    public void PricingEngine_AppliesRulesInOrderOnTheRunningTotal(int quantity, double unitPrice, double expectedFinal)
    {
        var engine = PricingEngine.CreateDefault();

        var processed = engine.Price(TestData.OrderWithLine(quantity, (decimal)unitPrice));

        Assert.Equal((decimal)expectedFinal, processed.FinalTotal);
    }
}
