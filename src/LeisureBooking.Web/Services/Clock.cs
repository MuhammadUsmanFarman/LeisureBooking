namespace LeisureBooking.Web.Services
{
    /// <summary>
    /// Abstraction over the system clock so time-based business rules
    /// (booking windows, cancellation cut-off) can be tested deterministically.
    /// </summary>
    public interface IClock
    {
        DateTime Now { get; }
    }

    public class SystemClock : IClock
    {
        public DateTime Now => DateTime.Now;
    }
}
