using LeisureBooking.Web.Data;
using LeisureBooking.Web.Models;

namespace LeisureBooking.Web.Services
{
    /// <summary>
    /// Business rules for Feature 2: Class Booking.
    /// </summary>
    public interface IBookingService
    {
        IReadOnlyList<FitnessClass> GetTimetable(int days);
        FitnessClass? GetClass(int classId);
        IReadOnlyList<Booking> GetAttendees(int classId);
        IReadOnlyList<Booking> GetMemberBookings(int memberId);
        OperationResult Book(int memberId, int classId);
        OperationResult Cancel(int bookingId);
    }

    public class BookingService : IBookingService
    {
        private readonly IBookingRepository _bookings;
        private readonly IClassRepository _classes;
        private readonly IMemberRepository _members;
        private readonly IClock _clock;

        public BookingService(IBookingRepository bookings, IClassRepository classes, IMemberRepository members, IClock clock)
        {
            _bookings = bookings;
            _classes = classes;
            _members = members;
            _clock = clock;
        }

        /// <summary>
        /// How many days ahead each membership tier may book. Premium members get
        /// priority access, as agreed with the product owner during prioritisation.
        /// </summary>
        public static int GetBookingWindowDays(MembershipType type) =>
            type == MembershipType.Premium ? 14 : 7;

        public IReadOnlyList<FitnessClass> GetTimetable(int days)
        {
            DateTime now = _clock.Now;
            return _classes.GetBetween(now, now.Date.AddDays(days + 1));
        }

        public FitnessClass? GetClass(int classId) => _classes.GetById(classId);

        public IReadOnlyList<Booking> GetAttendees(int classId) => _bookings.GetConfirmedForClass(classId);

        public IReadOnlyList<Booking> GetMemberBookings(int memberId) => _bookings.GetForMember(memberId);

        public OperationResult Book(int memberId, int classId)
        {
            DateTime now = _clock.Now;

            Member? member = _members.GetById(memberId);
            if (member is null)
            {
                return OperationResult.Fail("Member not found.");
            }
            if (!member.IsActive)
            {
                return OperationResult.Fail($"{member.FullName}'s membership is inactive, so they cannot book classes.");
            }

            FitnessClass? fitnessClass = _classes.GetById(classId);
            if (fitnessClass is null)
            {
                return OperationResult.Fail("Class not found.");
            }
            if (fitnessClass.StartTime <= now)
            {
                return OperationResult.Fail("This class has already started and can no longer be booked.");
            }

            int windowDays = GetBookingWindowDays(member.MembershipType);
            if (fitnessClass.StartTime.Date > now.Date.AddDays(windowDays))
            {
                return OperationResult.Fail(
                    $"{member.MembershipType} members can only book up to {windowDays} days in advance.");
            }
            if (_bookings.HasConfirmedBooking(memberId, classId))
            {
                return OperationResult.Fail($"{member.FullName} is already booked on {fitnessClass.Title}.");
            }

            FitnessClass? clash = _bookings.GetConfirmedClassesForMember(memberId)
                .FirstOrDefault(c => c.StartTime < fitnessClass.EndTime && fitnessClass.StartTime < c.EndTime);
            if (clash is not null)
            {
                return OperationResult.Fail(
                    $"{member.FullName} already has {clash.Title} at {clash.StartTime:HH:mm}, which overlaps this class.");
            }
            if (fitnessClass.IsFull)
            {
                return OperationResult.Fail($"{fitnessClass.Title} is full.");
            }

            int? bookingId = _bookings.AddIfSpaceAvailable(memberId, classId, now);
            return bookingId is null
                ? OperationResult.Fail($"{fitnessClass.Title} became full before the booking could be saved.")
                : OperationResult.Ok($"{member.FullName} is booked on {fitnessClass.Title} ({fitnessClass.StartTime:ddd dd MMM HH:mm}).", bookingId);
        }

        public OperationResult Cancel(int bookingId)
        {
            Booking? booking = _bookings.GetById(bookingId);
            if (booking is null)
            {
                return OperationResult.Fail("Booking not found.");
            }
            if (booking.Status == BookingStatus.Cancelled)
            {
                return OperationResult.Fail("This booking has already been cancelled.");
            }
            if (booking.ClassStart <= _clock.Now)
            {
                return OperationResult.Fail("Bookings cannot be cancelled after the class has started.");
            }

            _bookings.Cancel(bookingId, _clock.Now);
            return OperationResult.Ok($"Booking for {booking.ClassTitle} has been cancelled.", bookingId);
        }
    }
}
