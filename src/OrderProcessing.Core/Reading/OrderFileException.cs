namespace OrderProcessing.Core.Reading;

// Thrown when the whole input file cannot be used (missing, unreadable or not valid JSON).
// Problems inside a single order never throw; they are recorded on that order instead.
public class OrderFileException : Exception
{
    // Creates the exception with a message that is safe to show to the user.
    public OrderFileException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}
