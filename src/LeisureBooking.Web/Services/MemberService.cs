using LeisureBooking.Web.Data;
using LeisureBooking.Web.Models;

namespace LeisureBooking.Web.Services
{
    /// <summary>
    /// Business rules for Feature 1: Member Management.
    /// </summary>
    public interface IMemberService
    {
        IReadOnlyList<Member> Search(string? searchTerm, MembershipType? type, bool includeInactive);
        Member? GetById(int memberId);
        OperationResult Register(Member member);
        OperationResult Update(Member member);
        OperationResult Deactivate(int memberId);
        OperationResult Reactivate(int memberId);
    }

    public class MemberService : IMemberService
    {
        public const int MinimumAge = 16;

        private readonly IMemberRepository _members;
        private readonly IBookingRepository _bookings;
        private readonly IClock _clock;

        public MemberService(IMemberRepository members, IBookingRepository bookings, IClock clock)
        {
            _members = members;
            _bookings = bookings;
            _clock = clock;
        }

        public IReadOnlyList<Member> Search(string? searchTerm, MembershipType? type, bool includeInactive) =>
            _members.Search(searchTerm, type, includeInactive);

        public Member? GetById(int memberId) => _members.GetById(memberId);

        public OperationResult Register(Member member)
        {
            OperationResult validation = Validate(member, excludeMemberId: null);
            if (!validation.Success)
            {
                return validation;
            }

            member.JoinDate = _clock.Now.Date;
            member.IsActive = true;
            int id = _members.Add(member);
            return OperationResult.Ok($"{member.FullName} has been registered.", id);
        }

        public OperationResult Update(Member member)
        {
            if (_members.GetById(member.MemberId) is null)
            {
                return OperationResult.Fail("Member not found.");
            }

            OperationResult validation = Validate(member, member.MemberId);
            if (!validation.Success)
            {
                return validation;
            }

            _members.Update(member);
            return OperationResult.Ok($"{member.FullName}'s details have been updated.", member.MemberId);
        }

        /// <summary>
        /// Members are deactivated rather than deleted so booking history is kept.
        /// Any future bookings are cancelled to release spaces for other members.
        /// </summary>
        public OperationResult Deactivate(int memberId)
        {
            Member? member = _members.GetById(memberId);
            if (member is null)
            {
                return OperationResult.Fail("Member not found.");
            }
            if (!member.IsActive)
            {
                return OperationResult.Fail($"{member.FullName} is already inactive.");
            }

            DateTime now = _clock.Now;
            List<Booking> futureBookings = _bookings.GetForMember(memberId)
                .Where(b => b.Status == BookingStatus.Confirmed && b.ClassStart > now)
                .ToList();

            foreach (Booking booking in futureBookings)
            {
                _bookings.Cancel(booking.BookingId, now);
            }

            _members.SetActive(memberId, false);
            return OperationResult.Ok(
                $"{member.FullName} has been deactivated and {futureBookings.Count} future booking(s) cancelled.", memberId);
        }

        public OperationResult Reactivate(int memberId)
        {
            Member? member = _members.GetById(memberId);
            if (member is null)
            {
                return OperationResult.Fail("Member not found.");
            }
            if (member.IsActive)
            {
                return OperationResult.Fail($"{member.FullName} is already active.");
            }

            _members.SetActive(memberId, true);
            return OperationResult.Ok($"{member.FullName} has been reactivated.", memberId);
        }

        /// <summary>Rules that data annotations cannot express on their own.</summary>
        private OperationResult Validate(Member member, int? excludeMemberId)
        {
            DateTime today = _clock.Now.Date;

            if (member.DateOfBirth > today)
            {
                return OperationResult.Fail("Date of birth cannot be in the future.");
            }
            if (CalculateAge(member.DateOfBirth, today) < MinimumAge)
            {
                return OperationResult.Fail($"Members must be at least {MinimumAge} years old.");
            }
            if (_members.EmailExists(member.Email, excludeMemberId))
            {
                return OperationResult.Fail("A member with this email address already exists.");
            }
            return OperationResult.Ok("Valid");
        }

        public static int CalculateAge(DateTime dateOfBirth, DateTime today)
        {
            int age = today.Year - dateOfBirth.Year;
            if (dateOfBirth.Date > today.AddYears(-age))
            {
                age--;
            }
            return age;
        }
    }
}
