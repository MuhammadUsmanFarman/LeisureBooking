namespace LeisureBooking.Web.Models
{
    /// <summary>
    /// Result returned by service methods so controllers can show a clear
    /// message instead of relying on exceptions for expected business rule failures.
    /// </summary>
    public class OperationResult
    {
        public bool Success { get; private init; }
        public string Message { get; private init; } = string.Empty;
        public int? Id { get; private init; }

        public static OperationResult Ok(string message, int? id = null) =>
            new() { Success = true, Message = message, Id = id };

        public static OperationResult Fail(string message) =>
            new() { Success = false, Message = message };
    }
}
