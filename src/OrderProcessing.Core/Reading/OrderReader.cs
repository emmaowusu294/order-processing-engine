using System.Globalization;
using System.Text.Json;
using OrderProcessing.Core.Models;

namespace OrderProcessing.Core.Reading;

// Turns a JSON file into a list of Order objects.
// Each order is read on its own, so one badly typed order cannot break the others.
public class OrderReader
{
    // The only date format we accept, e.g. 2026-11-02.
    public const string DateFormat = "yyyy-MM-dd";

    // Reads orders from a file on disk.
    public IReadOnlyList<Order> ReadFile(string path)
    {
        // Stop early with a clear message if the file is not there.
        if (!File.Exists(path))
        {
            throw new OrderFileException($"Input file not found: {path}");
        }

        string json;
        try
        {
            // Load the whole file as text.
            json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The file exists but we are not allowed to read it, or it is locked.
            throw new OrderFileException($"Could not read input file {path}: {ex.Message}", ex);
        }

        return ReadJson(json);
    }

    // Reads orders from a JSON string. Public so tests can use it without files.
    public IReadOnlyList<Order> ReadJson(string json)
    {
        JsonDocument document;
        try
        {
            // Parse the text. This only fails if the JSON syntax itself is broken.
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new OrderFileException($"The input file is not valid JSON: {ex.Message}", ex);
        }

        // 'using' frees the memory JsonDocument borrowed once we are done.
        using (document)
        {
            // The file must be a list of orders: [ {...}, {...} ].
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new OrderFileException("The input file must contain a JSON array of orders.");
            }

            var orders = new List<Order>();
            int position = 1;

            // Read each order separately.
            foreach (JsonElement element in document.RootElement.EnumerateArray())
            {
                orders.Add(ReadOrder(element, position));
                position++;
            }

            return orders;
        }
    }

    // Builds one Order from one JSON element, recording any type problems.
    private static Order ReadOrder(JsonElement element, int position)
    {
        var order = new Order { Position = position };

        // Something like a number or string where an order should be.
        if (element.ValueKind != JsonValueKind.Object)
        {
            order.ReadProblems.Add("order is not a JSON object");
            return order;
        }

        // Simple fields: missing or wrongly typed values just become null.
        order.OrderId = ReadId(element);
        order.CustomerName = ReadText(element, "customerName");
        order.OrderDate = ReadDate(element);

        // Items: only read them if "items" really is a list.
        if (TryGetProperty(element, "items", out JsonElement items) && items.ValueKind == JsonValueKind.Array)
        {
            int lineNumber = 1;
            foreach (JsonElement itemElement in items.EnumerateArray())
            {
                ReadItem(itemElement, lineNumber, order);
                lineNumber++;
            }
        }

        return order;
    }

    // Reads one item and adds it to the order (or records why it could not).
    private static void ReadItem(JsonElement element, int lineNumber, Order order)
    {
        // An item must be an object like { "productName": ..., ... }.
        if (element.ValueKind != JsonValueKind.Object)
        {
            order.ReadProblems.Add($"item {lineNumber} is not a JSON object");
            return;
        }

        var item = new OrderItem
        {
            LineNumber = lineNumber,
            ProductName = ReadText(element, "productName"),
        };

        // Numbers are checked carefully because a wrong type is a skip reason.
        item.Quantity = ReadQuantity(element, item.Label, order.ReadProblems);
        item.UnitPrice = ReadUnitPrice(element, item.Label, order.ReadProblems);

        order.Items.Add(item);
    }

    // Reads "quantity", which must be a whole JSON number.
    private static int? ReadQuantity(JsonElement item, string label, List<string> problems)
    {
        // Missing or null.
        if (!TryGetProperty(item, "quantity", out JsonElement value) || value.ValueKind == JsonValueKind.Null)
        {
            problems.Add($"{label}: quantity is missing");
            return null;
        }

        // Text, true/false, a list, etc.
        if (value.ValueKind != JsonValueKind.Number)
        {
            problems.Add($"{label}: quantity is not a number");
            return null;
        }

        // A number, but with decimals (2.5) or too big for an int.
        if (!value.TryGetInt32(out int quantity))
        {
            problems.Add($"{label}: quantity must be a whole number");
            return null;
        }

        return quantity;
    }

    // Reads "unitPrice", which must be a JSON number.
    private static decimal? ReadUnitPrice(JsonElement item, string label, List<string> problems)
    {
        // Missing or null.
        if (!TryGetProperty(item, "unitPrice", out JsonElement value) || value.ValueKind == JsonValueKind.Null)
        {
            problems.Add($"{label}: unit price is missing");
            return null;
        }

        // Not a number, or a number too large to fit in a decimal.
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out decimal price))
        {
            problems.Add($"{label}: unit price is not a number");
            return null;
        }

        return price;
    }

    // Reads the order id. Text and plain numbers are both accepted.
    private static string? ReadId(JsonElement order)
    {
        if (!TryGetProperty(order, "orderId", out JsonElement value))
        {
            return null;
        }

        // A number id such as 1001 is kept exactly as written.
        string? id = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };

        // Blank ids count as missing.
        return string.IsNullOrWhiteSpace(id) ? null : id.Trim();
    }

    // Reads a text field. Anything that is not a JSON string becomes null.
    private static string? ReadText(JsonElement obj, string name)
    {
        if (TryGetProperty(obj, name, out JsonElement value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        return null;
    }

    // Reads "orderDate" in the yyyy-MM-dd format. Anything else becomes null.
    private static DateOnly? ReadDate(JsonElement order)
    {
        if (TryGetProperty(order, "orderDate", out JsonElement value)
            && value.ValueKind == JsonValueKind.String
            && DateOnly.TryParseExact(value.GetString(), DateFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateOnly date))
        {
            return date;
        }

        return null;
    }

    // Finds a property by name, ignoring upper/lower case (so "OrderId" also works).
    private static bool TryGetProperty(JsonElement obj, string name, out JsonElement value)
    {
        foreach (JsonProperty property in obj.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}
