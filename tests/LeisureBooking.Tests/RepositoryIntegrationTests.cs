using System.Data.Common;
using LeisureBooking.Web.Data;
using LeisureBooking.Web.Models;
using Xunit;

namespace LeisureBooking.Tests
{
    /// <summary>
    /// Integration tests that run the real SQL against a temporary SQLite database,
    /// checking the schema, constraints and repository queries together.
    /// </summary>
    public class RepositoryIntegrationTests : IDisposable
    {
        private static readonly DateTime Today = DateTime.Today;

        private readonly string _databasePath;
        private readonly SqliteConnectionFactory _factory;
        private readonly MemberRepository _members;
        private readonly ClassRepository _classes;
        private readonly BookingRepository _bookings;

        public RepositoryIntegrationTests()
        {
            _databasePath = Path.Combine(Path.GetTempPath(), $"leisure-test-{Guid.NewGuid():N}.db");
            _factory = new SqliteConnectionFactory($"Data Source={_databasePath}");
            new DatabaseInitialiser(_factory).Initialise(seedSampleData: true, Today);

            _members = new MemberRepository(_factory);
            _classes = new ClassRepository(_factory);
            _bookings = new BookingRepository(_factory);
        }

        public void Dispose()
        {
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }

        [Fact]
        public void Initialise_SeedsSampleData_OnlyOnce()
        {
            new DatabaseInitialiser(_factory).Initialise(seedSampleData: true, Today);

            Assert.Equal(6, _members.Search(null, null, includeInactive: true).Count);
        }

        [Fact]
        public void Search_ByPartialNameAndType_ReturnsMatches()
        {
            IReadOnlyList<Member> result = _members.Search("kha", MembershipType.Premium, includeInactive: false);

            Member member = Assert.Single(result);
            Assert.Equal("aisha.khan@example.com", member.Email);
        }

        [Fact]
        public void Search_ExcludesInactiveUnlessRequested()
        {
            Assert.DoesNotContain(_members.Search("Brown", null, includeInactive: false), m => m.LastName == "Brown");
            Assert.Contains(_members.Search("Brown", null, includeInactive: true), m => m.LastName == "Brown");
        }

        [Fact]
        public void AddAndGetById_RoundTripsAllFields()
        {
            var member = new Member
            {
                FirstName = "Lena", LastName = "Novak", Email = "lena.novak@example.com", Phone = "07700 900300",
                DateOfBirth = new DateTime(1999, 4, 5), MembershipType = MembershipType.Concession,
                JoinDate = Today, IsActive = true
            };

            int id = _members.Add(member);
            Member? saved = _members.GetById(id);

            Assert.NotNull(saved);
            Assert.Equal("Novak", saved!.LastName);
            Assert.Equal(new DateTime(1999, 4, 5), saved.DateOfBirth);
            Assert.Equal(MembershipType.Concession, saved.MembershipType);
        }

        [Fact]
        public void EmailExists_IsCaseInsensitive()
        {
            Assert.True(_members.EmailExists("AISHA.KHAN@EXAMPLE.COM"));
            Assert.False(_members.EmailExists("aisha.khan@example.com", excludeMemberId: 1));
        }

        [Fact]
        public void UniqueEmailConstraint_BlocksDuplicateInsert()
        {
            var duplicate = new Member
            {
                FirstName = "Copy", LastName = "Cat", Email = "tom.hughes@example.com", Phone = "07700 900999",
                DateOfBirth = new DateTime(1990, 1, 1), JoinDate = Today
            };

            Assert.ThrowsAny<DbException>(() => _members.Add(duplicate));
        }

        [Fact]
        public void GetById_ReturnsBookedCountForSeededFullClass()
        {
            FitnessClass? spin = _classes.GetById(3);

            Assert.NotNull(spin);
            Assert.Equal(3, spin!.BookedCount);
            Assert.True(spin.IsFull);
        }

        [Fact]
        public void AddIfSpaceAvailable_FullClass_InsertsNothing()
        {
            int? bookingId = _bookings.AddIfSpaceAvailable(5, 3, DateTime.Now);

            Assert.Null(bookingId);
            Assert.Equal(3, _classes.GetById(3)!.BookedCount);
        }

        [Fact]
        public void Cancel_ReleasesSpaceInFullClass()
        {
            Booking firstOnSpin = _bookings.GetConfirmedForClass(3).First();

            _bookings.Cancel(firstOnSpin.BookingId, DateTime.Now);

            Assert.Equal(2, _classes.GetById(3)!.BookedCount);
            Assert.NotNull(_bookings.AddIfSpaceAvailable(5, 3, DateTime.Now));
        }

        [Fact]
        public void ForeignKey_BookingForMissingMember_IsRejected()
        {
            Assert.ThrowsAny<DbException>(() => _bookings.AddIfSpaceAvailable(999, 1, DateTime.Now));
        }

        [Fact]
        public void GetBetween_ReturnsOnlyClassesInRange()
        {
            IReadOnlyList<FitnessClass> week = _classes.GetBetween(Today, Today.AddDays(8));

            Assert.Equal(6, week.Count);
            Assert.True(week.SequenceEqual(week.OrderBy(c => c.StartTime)));
        }
    }
}
