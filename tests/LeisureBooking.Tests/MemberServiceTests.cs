using LeisureBooking.Web.Models;
using LeisureBooking.Web.Services;
using Xunit;

namespace LeisureBooking.Tests
{
    /// <summary>
    /// Unit tests for Feature 1: Member Management business rules.
    /// </summary>
    public class MemberServiceTests
    {
        private static readonly DateTime Today = new(2026, 12, 1, 10, 0, 0);

        private readonly FakeMemberRepository _members = new();
        private readonly FakeBookingRepository _bookings = new();
        private readonly MemberService _service;

        public MemberServiceTests()
        {
            _bookings.Classes = new FakeClassRepository(_bookings);
            _service = new MemberService(_members, _bookings, new FixedClock(Today));
        }

        private static Member NewMember(string email = "new.member@example.com", int age = 30) => new()
        {
            FirstName = "Sam",
            LastName = "Taylor",
            Email = email,
            Phone = "07700 900200",
            DateOfBirth = Today.Date.AddYears(-age),
            MembershipType = MembershipType.Standard
        };

        [Fact]
        public void Register_ValidMember_SavesActiveMemberWithTodaysJoinDate()
        {
            OperationResult result = _service.Register(NewMember());

            Assert.True(result.Success);
            Member saved = Assert.Single(_members.Members);
            Assert.True(saved.IsActive);
            Assert.Equal(Today.Date, saved.JoinDate);
            Assert.Equal(result.Id, saved.MemberId);
        }

        [Fact]
        public void Register_UnderMinimumAge_IsRejected()
        {
            OperationResult result = _service.Register(NewMember(age: 15));

            Assert.False(result.Success);
            Assert.Contains("at least 16", result.Message);
            Assert.Empty(_members.Members);
        }

        [Fact]
        public void Register_ExactlyMinimumAgeToday_IsAccepted()
        {
            OperationResult result = _service.Register(NewMember(age: 16));

            Assert.True(result.Success);
        }

        [Fact]
        public void Register_DateOfBirthInFuture_IsRejected()
        {
            Member member = NewMember();
            member.DateOfBirth = Today.AddDays(1);

            OperationResult result = _service.Register(member);

            Assert.False(result.Success);
            Assert.Contains("future", result.Message);
        }

        [Fact]
        public void Register_DuplicateEmailDifferentCase_IsRejected()
        {
            _service.Register(NewMember("aisha.khan@example.com"));

            OperationResult result = _service.Register(NewMember("AISHA.KHAN@example.com"));

            Assert.False(result.Success);
            Assert.Contains("already exists", result.Message);
            Assert.Single(_members.Members);
        }

        [Fact]
        public void Update_KeepingOwnEmail_IsAccepted()
        {
            int id = _service.Register(NewMember()).Id!.Value;
            Member edited = NewMember();
            edited.MemberId = id;
            edited.LastName = "Taylor-Jones";

            OperationResult result = _service.Update(edited);

            Assert.True(result.Success);
            Assert.Equal("Taylor-Jones", _members.GetById(id)!.LastName);
        }

        [Fact]
        public void Update_ToAnotherMembersEmail_IsRejected()
        {
            _service.Register(NewMember("first@example.com"));
            int secondId = _service.Register(NewMember("second@example.com")).Id!.Value;
            Member edited = NewMember("first@example.com");
            edited.MemberId = secondId;

            OperationResult result = _service.Update(edited);

            Assert.False(result.Success);
        }

        [Fact]
        public void Update_UnknownMember_ReturnsNotFound()
        {
            Member ghost = NewMember();
            ghost.MemberId = 999;

            OperationResult result = _service.Update(ghost);

            Assert.False(result.Success);
            Assert.Equal("Member not found.", result.Message);
        }

        [Fact]
        public void Deactivate_CancelsOnlyFutureConfirmedBookings()
        {
            int id = _service.Register(NewMember()).Id!.Value;
            _bookings.Bookings.Add(new Booking { BookingId = 1, MemberId = id, ClassStart = Today.AddDays(2) });
            _bookings.Bookings.Add(new Booking { BookingId = 2, MemberId = id, ClassStart = Today.AddDays(-2) });

            OperationResult result = _service.Deactivate(id);

            Assert.True(result.Success);
            Assert.False(_members.GetById(id)!.IsActive);
            Assert.Equal(BookingStatus.Cancelled, _bookings.GetById(1)!.Status);
            Assert.Equal(BookingStatus.Confirmed, _bookings.GetById(2)!.Status);
            Assert.Contains("1 future booking", result.Message);
        }

        [Fact]
        public void Deactivate_AlreadyInactiveMember_IsRejected()
        {
            int id = _service.Register(NewMember()).Id!.Value;
            _service.Deactivate(id);

            OperationResult result = _service.Deactivate(id);

            Assert.False(result.Success);
        }

        [Fact]
        public void Reactivate_InactiveMember_SetsActive()
        {
            int id = _service.Register(NewMember()).Id!.Value;
            _service.Deactivate(id);

            OperationResult result = _service.Reactivate(id);

            Assert.True(result.Success);
            Assert.True(_members.GetById(id)!.IsActive);
        }

        [Theory]
        [InlineData("2000-12-01", 26)]
        [InlineData("2000-12-02", 25)]
        [InlineData("2010-06-15", 16)]
        public void CalculateAge_HandlesBirthdayBoundary(string dateOfBirth, int expectedAge)
        {
            int age = MemberService.CalculateAge(DateTime.Parse(dateOfBirth), Today.Date);

            Assert.Equal(expectedAge, age);
        }
    }
}
