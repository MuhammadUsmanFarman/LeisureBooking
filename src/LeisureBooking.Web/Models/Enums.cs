namespace LeisureBooking.Web.Models
{
    /// <summary>
    /// Membership tiers offered by the leisure centre. The tier controls how far
    /// in advance a member may book a class.
    /// </summary>
    public enum MembershipType
    {
        Standard,
        Premium,
        Concession
    }

    /// <summary>
    /// Lifecycle states of a class booking.
    /// </summary>
    public enum BookingStatus
    {
        Confirmed,
        Cancelled
    }
}
