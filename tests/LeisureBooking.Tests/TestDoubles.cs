using LeisureBooking.Web.Data;
using LeisureBooking.Web.Models;
using LeisureBooking.Web.Services;

namespace LeisureBooking.Tests
{
    /// <summary>Clock fixed at a known time so date-based rules are repeatable.</summary>
    public class FixedClock : IClock
    {
        public FixedClock(DateTime now) => Now = now;
        public DateTime Now { get; set; }
    }

    /// <summary>In-memory member store used to test MemberService without a database.</summary>
    public class FakeMemberRepository : IMemberRepository
    {
        public List<Member> Members { get; } = new();

        public IReadOnlyList<Member> Search(string? searchTerm, MembershipType? type, bool includeInactive) =>
            Members.Where(m => (includeInactive || m.IsActive)
                               && (type is null || m.MembershipType == type)
                               && (string.IsNullOrWhiteSpace(searchTerm)
                                   || m.FullName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                                   || m.Email.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
                   .ToList();

        public Member? GetById(int memberId) => Members.FirstOrDefault(m => m.MemberId == memberId);

        public bool EmailExists(string email, int? excludeMemberId = null) =>
            Members.Any(m => m.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase)
                             && m.MemberId != (excludeMemberId ?? 0));

        public int Add(Member member)
        {
            member.MemberId = Members.Count == 0 ? 1 : Members.Max(m => m.MemberId) + 1;
            Members.Add(member);
            return member.MemberId;
        }

        public void Update(Member member)
        {
            Members.RemoveAll(m => m.MemberId == member.MemberId);
            Members.Add(member);
        }

        public void SetActive(int memberId, bool isActive) => GetById(memberId)!.IsActive = isActive;

        public int CountActive() => Members.Count(m => m.IsActive);
    }

    /// <summary>In-memory timetable whose booked counts are calculated from the fake booking store.</summary>
    public class FakeClassRepository : IClassRepository
    {
        private readonly FakeBookingRepository _bookings;

        public FakeClassRepository(FakeBookingRepository bookings) => _bookings = bookings;

        public List<FitnessClass> Classes { get; } = new();

        public IReadOnlyList<FitnessClass> GetBetween(DateTime from, DateTime to) =>
            Classes.Where(c => c.StartTime >= from && c.StartTime < to).Select(WithCount).ToList();

        public FitnessClass? GetById(int classId)
        {
            FitnessClass? found = Classes.FirstOrDefault(c => c.ClassId == classId);
            return found is null ? null : WithCount(found);
        }

        private FitnessClass WithCount(FitnessClass c)
        {
            c.BookedCount = _bookings.Bookings.Count(b => b.ClassId == c.ClassId && b.Status == BookingStatus.Confirmed);
            return c;
        }
    }

    /// <summary>In-memory booking store. SimulateRaceCondition mimics another user taking the last space.</summary>
    public class FakeBookingRepository : IBookingRepository
    {
        public List<Booking> Bookings { get; } = new();
        public FakeClassRepository? Classes { get; set; }
        public bool SimulateRaceCondition { get; set; }

        public Booking? GetById(int bookingId) => Bookings.FirstOrDefault(b => b.BookingId == bookingId);

        public IReadOnlyList<Booking> GetForMember(int memberId) => Bookings.Where(b => b.MemberId == memberId).ToList();

        public IReadOnlyList<Booking> GetConfirmedForClass(int classId) =>
            Bookings.Where(b => b.ClassId == classId && b.Status == BookingStatus.Confirmed).ToList();

        public IReadOnlyList<FitnessClass> GetConfirmedClassesForMember(int memberId) =>
            Bookings.Where(b => b.MemberId == memberId && b.Status == BookingStatus.Confirmed)
                    .Select(b => Classes!.Classes.First(c => c.ClassId == b.ClassId))
                    .ToList();

        public bool HasConfirmedBooking(int memberId, int classId) =>
            Bookings.Any(b => b.MemberId == memberId && b.ClassId == classId && b.Status == BookingStatus.Confirmed);

        public int? AddIfSpaceAvailable(int memberId, int classId, DateTime bookedAt)
        {
            if (SimulateRaceCondition)
            {
                return null;
            }

            FitnessClass fitnessClass = Classes!.Classes.First(c => c.ClassId == classId);
            var booking = new Booking
            {
                BookingId = Bookings.Count + 1,
                MemberId = memberId,
                ClassId = classId,
                BookedAt = bookedAt,
                ClassStart = fitnessClass.StartTime,
                ClassTitle = fitnessClass.Title
            };
            Bookings.Add(booking);
            return booking.BookingId;
        }

        public void Cancel(int bookingId, DateTime cancelledAt)
        {
            Booking booking = GetById(bookingId)!;
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = cancelledAt;
        }

        public int CountConfirmedSince(DateTime from) =>
            Bookings.Count(b => b.Status == BookingStatus.Confirmed && b.ClassStart >= from);
    }
}
