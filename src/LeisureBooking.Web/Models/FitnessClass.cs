namespace LeisureBooking.Web.Models
{
    /// <summary>
    /// A scheduled fitness class session that members can book (Feature 2: Class Booking).
    /// </summary>
    public class FitnessClass
    {
        public int ClassId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int InstructorId { get; set; }
        public string InstructorName { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public int DurationMinutes { get; set; }
        public int Capacity { get; set; }

        /// <summary>Number of confirmed bookings, filled in by the repository.</summary>
        public int BookedCount { get; set; }

        public DateTime EndTime => StartTime.AddMinutes(DurationMinutes);
        public int SpacesLeft => Math.Max(0, Capacity - BookedCount);
        public bool IsFull => BookedCount >= Capacity;
    }
}
