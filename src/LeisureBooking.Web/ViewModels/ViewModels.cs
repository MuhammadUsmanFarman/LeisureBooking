using LeisureBooking.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LeisureBooking.Web.ViewModels
{
    /// <summary>Dashboard summary shown on the home page.</summary>
    public class DashboardViewModel
    {
        public int ActiveMembers { get; set; }
        public int UpcomingClasses { get; set; }
        public int UpcomingBookings { get; set; }
        public IReadOnlyList<FitnessClass> NextClasses { get; set; } = Array.Empty<FitnessClass>();
    }

    /// <summary>Member list with the current search and filter values.</summary>
    public class MemberIndexViewModel
    {
        public IReadOnlyList<Member> Members { get; set; } = Array.Empty<Member>();
        public string? SearchTerm { get; set; }
        public MembershipType? MembershipType { get; set; }
        public bool IncludeInactive { get; set; }
    }

    /// <summary>Member profile with booking history.</summary>
    public class MemberDetailsViewModel
    {
        public Member Member { get; set; } = new();
        public int Age { get; set; }
        public int BookingWindowDays { get; set; }
        public IReadOnlyList<Booking> UpcomingBookings { get; set; } = Array.Empty<Booking>();
        public IReadOnlyList<Booking> PastAndCancelledBookings { get; set; } = Array.Empty<Booking>();
    }

    /// <summary>Class timetable grouped by day.</summary>
    public class TimetableViewModel
    {
        public int Days { get; set; }
        public IReadOnlyList<IGrouping<DateTime, FitnessClass>> ClassesByDay { get; set; } =
            Array.Empty<IGrouping<DateTime, FitnessClass>>();
    }

    /// <summary>Form model for booking a member onto a class.</summary>
    public class BookClassViewModel
    {
        public FitnessClass FitnessClass { get; set; } = new();
        public int? MemberId { get; set; }
        public IEnumerable<SelectListItem> Members { get; set; } = Array.Empty<SelectListItem>();
        public IReadOnlyList<Booking> Attendees { get; set; } = Array.Empty<Booking>();
    }
}
