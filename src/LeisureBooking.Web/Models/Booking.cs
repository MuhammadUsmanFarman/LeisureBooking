namespace LeisureBooking.Web.Models
{
    /// <summary>
    /// Links a member to a fitness class. Cancelled bookings are kept for history
    /// rather than deleted, so attendance records remain complete.
    /// </summary>
    public class Booking
    {
        public int BookingId { get; set; }
        public int MemberId { get; set; }
        public int ClassId { get; set; }
        public DateTime BookedAt { get; set; }
        public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
        public DateTime? CancelledAt { get; set; }

        // Display fields populated by joins in the repository.
        public string MemberName { get; set; } = string.Empty;
        public string ClassTitle { get; set; } = string.Empty;
        public DateTime ClassStart { get; set; }
        public string Room { get; set; } = string.Empty;
    }
}
