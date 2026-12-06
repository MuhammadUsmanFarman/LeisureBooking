using LeisureBooking.Web.Models;
using LeisureBooking.Web.Services;
using Xunit;

namespace LeisureBooking.Tests
{
    /// <summary>
    /// Unit tests for Feature 2: Class Booking business rules.
    /// </summary>
    public class BookingServiceTests
    {
        private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0);

        private readonly FakeMemberRepository _members = new();
        private readonly FakeBookingRepository _bookings = new();
        private readonly FakeClassRepository _classes;
        private readonly FixedClock _clock = new(Now);
        private readonly BookingService _service;

        public BookingServiceTests()
        {
            _classes = new FakeClassRepository(_bookings);
            _bookings.Classes = _classes;
            _service = new BookingService(_bookings, _classes, _members, _clock);

            _members.Members.Add(new Member { MemberId = 1, FirstName = "Aisha", LastName = "Khan", MembershipType = MembershipType.Premium, IsActive = true });
            _members.Members.Add(new Member { MemberId = 2, FirstName = "Tom", LastName = "Hughes", MembershipType = MembershipType.Standard, IsActive = true });
            _members.Members.Add(new Member { MemberId = 3, FirstName = "Oliver", LastName = "Brown", MembershipType = MembershipType.Standard, IsActive = false });

            AddClass(1, "Morning Yoga", Now.AddDays(1), capacity: 10);
            AddClass(2, "Spin Express", Now.AddDays(2), capacity: 1);
            AddClass(3, "Yoga Flow", Now.AddDays(10), capacity: 10);
            AddClass(4, "Pilates", Now.AddDays(1).AddMinutes(30), capacity: 10);
            AddClass(5, "Past Class", Now.AddHours(-1), capacity: 10);
            AddClass(6, "Far Future", Now.AddDays(20), capacity: 10);
        }

        private void AddClass(int id, string title, DateTime start, int capacity) =>
            _classes.Classes.Add(new FitnessClass { ClassId = id, Title = title, StartTime = start, DurationMinutes = 60, Capacity = capacity });

        [Fact]
        public void Book_ValidRequest_CreatesConfirmedBooking()
        {
            OperationResult result = _service.Book(2, 1);

            Assert.True(result.Success);
            Booking booking = Assert.Single(_bookings.Bookings);
            Assert.Equal(BookingStatus.Confirmed, booking.Status);
            Assert.Equal(Now, booking.BookedAt);
        }

        [Fact]
        public void Book_UnknownMember_IsRejected()
        {
            Assert.Equal("Member not found.", _service.Book(99, 1).Message);
        }

        [Fact]
        public void Book_UnknownClass_IsRejected()
        {
            Assert.Equal("Class not found.", _service.Book(1, 99).Message);
        }

        [Fact]
        public void Book_InactiveMember_IsRejected()
        {
            OperationResult result = _service.Book(3, 1);

            Assert.False(result.Success);
            Assert.Contains("inactive", result.Message);
        }

        [Fact]
        public void Book_ClassAlreadyStarted_IsRejected()
        {
            OperationResult result = _service.Book(1, 5);

            Assert.False(result.Success);
            Assert.Contains("already started", result.Message);
        }

        [Fact]
        public void Book_StandardMemberBeyondSevenDays_IsRejected()
        {
            OperationResult result = _service.Book(2, 3);

            Assert.False(result.Success);
            Assert.Contains("7 days", result.Message);
        }

        [Fact]
        public void Book_PremiumMemberWithinFourteenDays_IsAccepted()
        {
            Assert.True(_service.Book(1, 3).Success);
        }

        [Fact]
        public void Book_PremiumMemberBeyondFourteenDays_IsRejected()
        {
            Assert.Contains("14 days", _service.Book(1, 6).Message);
        }

        [Fact]
        public void Book_SameClassTwice_IsRejected()
        {
            _service.Book(1, 1);

            OperationResult result = _service.Book(1, 1);

            Assert.False(result.Success);
            Assert.Contains("already booked", result.Message);
            Assert.Single(_bookings.Bookings);
        }

        [Fact]
        public void Book_OverlappingClass_IsRejected()
        {
            _service.Book(1, 1);

            OperationResult result = _service.Book(1, 4);

            Assert.False(result.Success);
            Assert.Contains("overlaps", result.Message);
        }

        [Fact]
        public void Book_FullClass_IsRejected()
        {
            _service.Book(1, 2);

            OperationResult result = _service.Book(2, 2);

            Assert.False(result.Success);
            Assert.Contains("full", result.Message);
        }

        [Fact]
        public void Book_LastSpaceTakenConcurrently_ReturnsFriendlyFailure()
        {
            _bookings.SimulateRaceCondition = true;

            OperationResult result = _service.Book(2, 1);

            Assert.False(result.Success);
            Assert.Contains("became full", result.Message);
        }

        [Fact]
        public void Book_AfterCancellation_SameMemberCanRebook()
        {
            int bookingId = _service.Book(2, 1).Id!.Value;
            _service.Cancel(bookingId);

            Assert.True(_service.Book(2, 1).Success);
        }

        [Fact]
        public void Cancel_FutureBooking_FreesTheSpace()
        {
            int bookingId = _service.Book(1, 2).Id!.Value;

            OperationResult result = _service.Cancel(bookingId);

            Assert.True(result.Success);
            Assert.False(_classes.GetById(2)!.IsFull);
            Assert.True(_service.Book(2, 2).Success);
        }

        [Fact]
        public void Cancel_AlreadyCancelled_IsRejected()
        {
            int bookingId = _service.Book(1, 1).Id!.Value;
            _service.Cancel(bookingId);

            Assert.Contains("already been cancelled", _service.Cancel(bookingId).Message);
        }

        [Fact]
        public void Cancel_AfterClassStarted_IsRejected()
        {
            int bookingId = _service.Book(1, 1).Id!.Value;
            _clock.Now = Now.AddDays(1).AddMinutes(5);

            OperationResult result = _service.Cancel(bookingId);

            Assert.False(result.Success);
            Assert.Contains("after the class has started", result.Message);
        }

        [Fact]
        public void Cancel_UnknownBooking_IsRejected()
        {
            Assert.Equal("Booking not found.", _service.Cancel(42).Message);
        }

        [Theory]
        [InlineData(MembershipType.Premium, 14)]
        [InlineData(MembershipType.Standard, 7)]
        [InlineData(MembershipType.Concession, 7)]
        public void GetBookingWindowDays_MatchesMembershipRules(MembershipType type, int expectedDays)
        {
            Assert.Equal(expectedDays, BookingService.GetBookingWindowDays(type));
        }

        [Fact]
        public void GetTimetable_ExcludesPastClassesAndOrdersFromNow()
        {
            IReadOnlyList<FitnessClass> timetable = _service.GetTimetable(14);

            Assert.DoesNotContain(timetable, c => c.ClassId == 5);
            Assert.DoesNotContain(timetable, c => c.ClassId == 6);
            Assert.Contains(timetable, c => c.ClassId == 3);
        }
    }
}
