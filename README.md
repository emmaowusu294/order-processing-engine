# Order Processing Engine

A C# .NET 10 console app that reads customer orders from a JSON file, checks them for bad data,
prices them using a set of discount and fee rules, and produces LINQ reports.

## What it does

1. **Reads** orders from a JSON file. Each order has `orderId`, `customerName`, `orderDate` and
   `items` (each item has `productName`, `quantity`, `unitPrice`).
2. **Validates** each order on its own. A bad order is skipped and the reason is recorded;
   it never stops the other orders.
3. **Prices** each valid order: line totals (quantity x unit price), subtotal, discounts, fees
   and final total.
4. **Reports** (built with LINQ):
   - Summary: orders read, processed, skipped, total revenue
   - Top 3 customers by total spent
   - Sales per day (date and total), sorted by date
   - Skipped orders with the reason for each
5. **Outputs** a short summary on the console and saves the full report to a text file.

## How to run

You need the .NET 10 SDK (or newer) installed. The commands below are run from the repository root.

```bash
# With your own files
dotnet run --project src/OrderProcessing.App -- <input.json> <report.txt>

# With no arguments it uses samples/orders.json and writes samples/report.txt
dotnet run --project src/OrderProcessing.App
```

With no arguments the app finds the project root by walking up from the current folder until it
finds `OrderProcessingEngine.sln`, then uses the `samples` folder there. This means pressing Run
in Visual Studio (which starts the app in `src/OrderProcessing.App/bin/Debug/net10.0`) works too.
If the `.sln` cannot be found, the app prints a clear error and exits with code 1. File paths given
as arguments are used exactly as given (relative paths are relative to the current folder).

Exit code is `0` on success and `1` if the input file is missing, is not valid JSON, the report
cannot be written, the wrong number of arguments is given, or (with no arguments) the project
root cannot be found.

## How to test

```bash
dotnet build
dotnet test
```

There are 15 xUnit test methods (49 test cases, most use `[Theory]` + `[InlineData]`):

| Test class | What it covers |
|---|---|
| `PricingTests` | Each pricing rule on its own, and the engine applying them in order |
| `OrderValidatorTests` | Every kind of bad data, plus valid edge cases (e.g. a free item) |
| `OrderReaderTests` | Reading good and badly typed orders, non-numeric values, missing file, invalid JSON |
| `OrderProcessorTests` | Bad and duplicate orders are skipped while the rest are processed |
| `ReportBuilderTests` | Summary, top customers, sales per day, skipped list |
| `AppRunnerTests` | Running the whole app: success, missing file, invalid JSON, wrong arguments, no arguments started from a build folder, no `.sln` found |

## Project structure

```
OrderProcessingEngine.sln
samples/
  orders.json              sample input: a provisions shop in Kumasi (16 orders, 6 of them bad)
  report.txt               report generated from orders.json
src/
  OrderProcessing.Core/    all the logic, no Console calls
    Models/                Order, OrderItem, ProcessedOrder, SkippedOrder, PriceAdjustment, ProcessingResult
    Reading/               OrderReader (JSON -> Order), OrderFileException
    Validation/            OrderValidator (one order -> list of reasons)
    Pricing/               IPricingRule, PricingContext, the three rules, PricingEngine
    Processing/            OrderProcessor (validate + price every order)
    Reporting/             ReportBuilder (LINQ reports), ReportWriter (text output), report models
  OrderProcessing.App/
    Program.cs             thin: passes the arguments and current folder to AppRunner
    AppRunner.cs           picks file paths, runs read -> process -> report, writes to a TextWriter
tests/
  OrderProcessing.Tests/   xUnit tests
```

### Why it is split this way

- **Core has no `Console` calls.** All logic lives in a class library, so it can be tested
  directly and reused from another kind of app (web API, desktop) without changes.
- **One job per class.** The reader only reads, the validator only checks, the rules only price,
  the report builder only calculates, the writer only formats. When something is wrong you know
  which file to open.
- **Pricing rules are pluggable.** Every rule implements `IPricingRule`. To add a rule, write a
  new class and add it to the list in `PricingEngine.CreateDefault()`. No other rule changes.
- **`AppRunner` takes a `TextWriter`.** The real program passes `Console.Out`; tests pass a
  `StringWriter` and check what was printed. `Program.cs` stays a few lines long.
- **`ReportWriter` writes to any `TextWriter`.** The same code writes the console summary and
  the report file.

## Pricing rules

Rules run in this order. Each rule sees the running total after the rules before it.

| # | Rule | Condition | Effect |
|---|---|---|---|
| 1 | Bulk discount | A line has quantity **10 or more** | 5% off that line |
| 2 | Big order discount | Total after bulk discounts is **over GHS 500** | 10% off that total |
| 3 | Delivery fee | Total after all discounts is **under GHS 100** | + GHS 20 |

The order matters. Examples (all from the tests):

- 10 x GHS 52.00 = 520.00 → bulk −26.00 → 494.00. Now *not* over 500, so no big-order discount. **Final 494.00**
- 10 x GHS 10.00 = 100.00 → bulk −5.00 → 95.00. Now under 100, so + 20 delivery. **Final 115.00**
- 12 x GHS 50.00 = 600.00 → bulk −30.00 → 570.00 → big order −57.00. **Final 513.00**

## Bad data and what happens to it

An order is **skipped** (not priced, not counted in revenue) if any of these are true.
All reasons are recorded, not just the first, and listed in the report.

| Problem | Example reason in the report |
|---|---|
| Missing or empty customer name | `customer name is missing or empty` |
| Missing or invalid date | `order date is missing or not a valid yyyy-MM-dd date` |
| No items | `order has no items` |
| Quantity 0 or less | `item 1 (Milo tin 400g): quantity must be more than 0 (was 0)` |
| Negative price | `item 2 (Sardines tin): unit price cannot be negative` |
| Quantity not a number | `item 1 (Rice): quantity is not a number` |
| Quantity has decimals | `item 1 (Rice): quantity must be a whole number` |
| Price not a number | `item 1 (Gari 5kg): unit price is not a number` |
| Quantity or price missing | `item 1 (Rice): unit price is missing` |
| Duplicate order id | `duplicate order id 'KSI-1002'` |
| Missing order id | `order id is missing` |
| Missing product name | `item 1: product name is missing` |
| Order or item is not a JSON object | `order is not a JSON object` |

If the **whole file** is missing, is not valid JSON, or is not a JSON array, the app prints a
clear `Error: ...` message, writes no report, and exits with code 1. It does not crash.

## Sample output

The sample file holds orders from a provisions shop in Kumasi, 1 to 4 December 2026.

Console (from `dotnet run --project src/OrderProcessing.App`; the saved path is the full path
on your computer):

```
SUMMARY
-------
Orders read:      16
Orders processed: 10
Orders skipped:   6
Total revenue:    GHS 4,436.80

TOP 3 CUSTOMERS BY TOTAL SPENT
------------------------------
1. Efua Quansah           GHS 1,581.75  (1 order)
2. Kwame Mensah           GHS 1,156.50  (3 orders)
3. Akosua Boateng           GHS 910.80  (2 orders)

Full report saved to <project root>\samples\report.txt
```

Part of `samples/report.txt`:

```
SALES PER DAY
-------------
2026-12-01      GHS 889.80  (3 orders)
2026-12-02      GHS 604.00  (2 orders)
2026-12-03    GHS 2,697.75  (3 orders)
2026-12-04      GHS 245.25  (2 orders)

PROCESSED ORDERS
----------------
KSI-1004 | Ama Serwaa | 2026-12-02
    Milo tin 400g              10 x    GHS 52.00 =     GHS 520.00
    Subtotal                                           GHS 520.00
    Bulk discount 5% on Milo tin 400g                  -GHS 26.00
    Final total                                        GHS 494.00
...
KSI-1008 | Efua Quansah | 2026-12-03
    Indomie carton             10 x   GHS 185.00 =   GHS 1,850.00
    Subtotal                                         GHS 1,850.00
    Bulk discount 5% on Indomie carton                 -GHS 92.50
    Big order discount 10%                            -GHS 175.75
    Final total                                      GHS 1,581.75
...

SKIPPED ORDERS
--------------
#11 KSI-1011 - (no name): customer name is missing or empty
#12 KSI-1012 - Ama Serwaa: order date is missing or not a valid yyyy-MM-dd date
#13 KSI-1013 - Kofi Agyeman: order has no items
#14 KSI-1014 - Efua Quansah: item 1 (Milo tin 400g): quantity must be more than 0 (was 0); item 2 (Sardines tin): unit price cannot be negative
#15 KSI-1015 - Yaw Asante: item 1 (Gari 5kg): unit price is not a number
#16 KSI-1002 - Ama Serwaa: duplicate order id 'KSI-1002'
```

## Assumptions

These are design choices that might surprise you:

- **Money is never rounded during calculation**, only when displayed (2 decimal places).
  For example, 10% off GHS 899.99 is stored as 89.999 and shown as `-GHS 90.00`, and the final
  total 809.991 is shown as `GHS 809.99`. Because of this, a column of displayed values may
  occasionally differ by GHS 0.01 from the displayed total.
- **"Over 500" and "under 100" are strict.** A total of exactly GHS 500.00 gets no big-order
  discount; exactly GHS 100.00 pays no delivery fee.
- **Bulk discount is per line, not per order.** Two lines of 6 units each do not qualify.
- **Total revenue is the sum of final totals**, so it includes delivery fees.
- **Duplicate ids: the first order in the file wins.** Every later order with the same id is
  skipped, even if the first one was itself skipped for another reason. Ids are compared
  exactly (case-sensitive), after trimming spaces.
- **Numbers must be real JSON numbers.** `"quantity": "5"` (in quotes) is treated as "not a number".
  Quantity must be a whole number written without decimals (`2`, not `2.0` or `2.5`).
- **A price of 0 is allowed** (a free item). Only negative prices are rejected.
- **Dates must be `yyyy-MM-dd`** (e.g. `2026-12-01`). Other formats, times, and impossible dates
  like `2026-12-32` count as invalid.
- **Order ids may be text or a number** (`"KSI-1001"` or `1001`); a number is kept as written.
- **JSON property names are matched ignoring case** (`orderId`, `OrderId` and `ORDERID` all work).
- **Customers are grouped ignoring case** in the top-customers report, and the first spelling
  seen is displayed. Ties are broken alphabetically.
- **A missing product name is a skip reason**, in addition to the rules in the brief.
- **Every reason is listed.** An order with several problems shows all of them, separated by `;`.
- **Arguments must be exactly 0 or 2.** Giving only an input file shows the usage message,
  so the sample report is never overwritten by accident.
- **The report has no timestamp**, so running the app twice on the same input gives the same file.
- **The report folder is created** if it does not exist. An existing report file is overwritten.
- **Currency is always GHS** and all formatting uses `CultureInfo.InvariantCulture`
  (e.g. `1,234.50`), whatever the computer's regional settings.

## Known limitations

- The whole file is loaded into memory, so very large files (hundreds of MB) are not a good fit.
- Only one currency (GHS) is supported; there is no tax.
- Pricing rule values (5%, GHS 500, GHS 20, ...) are constants in code, not read from a config file.
- A quantity larger than about 2.1 billion is reported as "must be a whole number" because it
  does not fit in an `int`.
- Errors are written to standard output, not standard error.
- With no arguments the app must be started somewhere inside the project folder, because it
  looks for `OrderProcessingEngine.sln` to find the `samples` folder.
