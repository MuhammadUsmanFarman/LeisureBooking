using System.Data.Common;
using LeisureBooking.Web.Models;

namespace LeisureBooking.Web.Data
{
    /// <summary>
    /// Data access contract for members. Keeping SQL behind an interface lets the
    /// service layer be unit tested with an in-memory fake.
    /// </summary>
    public interface IMemberRepository
    {
        IReadOnlyList<Member> Search(string? searchTerm, MembershipType? type, bool includeInactive);
        Member? GetById(int memberId);
        bool EmailExists(string email, int? excludeMemberId = null);
        int Add(Member member);
        void Update(Member member);
        void SetActive(int memberId, bool isActive);
        int CountActive();
    }

    /// <summary>
    /// ADO.NET implementation using parameterised queries to prevent SQL injection.
    /// </summary>
    public class MemberRepository : IMemberRepository
    {
        private const string SelectColumns =
            "SELECT MemberId, FirstName, LastName, Email, Phone, DateOfBirth, MembershipType, JoinDate, IsActive FROM Members";

        private readonly IDbConnectionFactory _connectionFactory;

        public MemberRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public IReadOnlyList<Member> Search(string? searchTerm, MembershipType? type, bool includeInactive)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();

            var filters = new List<string>();
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                filters.Add("(FirstName LIKE @term OR LastName LIKE @term OR Email LIKE @term OR (FirstName || ' ' || LastName) LIKE @term)");
                command.AddParameter("@term", $"%{searchTerm.Trim()}%");
            }
            if (type.HasValue)
            {
                filters.Add("MembershipType = @type");
                command.AddParameter("@type", type.Value.ToString());
            }
            if (!includeInactive)
            {
                filters.Add("IsActive = 1");
            }

            string where = filters.Count > 0 ? " WHERE " + string.Join(" AND ", filters) : string.Empty;
            command.CommandText = SelectColumns + where + " ORDER BY LastName, FirstName;";

            var members = new List<Member>();
            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                members.Add(Map(reader));
            }
            return members;
        }

        public Member? GetById(int memberId)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = SelectColumns + " WHERE MemberId = @id;";
            command.AddParameter("@id", memberId);

            using DbDataReader reader = command.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        public bool EmailExists(string email, int? excludeMemberId = null)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Members WHERE Email = @email COLLATE NOCASE AND MemberId <> @exclude;";
            command.AddParameter("@email", email.Trim());
            command.AddParameter("@exclude", excludeMemberId ?? 0);
            return Convert.ToInt64(command.ExecuteScalar()) > 0;
        }

        public int Add(Member member)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO Members (FirstName, LastName, Email, Phone, DateOfBirth, MembershipType, JoinDate, IsActive)
                                    VALUES (@first, @last, @email, @phone, @dob, @type, @joined, @active);
                                    SELECT last_insert_rowid();";
            BindMember(command, member);
            command.AddParameter("@joined", member.JoinDate.ToDbDate());
            return Convert.ToInt32(command.ExecuteScalar());
        }

        public void Update(Member member)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = @"UPDATE Members SET FirstName = @first, LastName = @last, Email = @email, Phone = @phone,
                                    DateOfBirth = @dob, MembershipType = @type, IsActive = @active
                                    WHERE MemberId = @id;";
            BindMember(command, member);
            command.AddParameter("@id", member.MemberId);
            command.ExecuteNonQuery();
        }

        public void SetActive(int memberId, bool isActive)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE Members SET IsActive = @active WHERE MemberId = @id;";
            command.AddParameter("@active", isActive ? 1 : 0);
            command.AddParameter("@id", memberId);
            command.ExecuteNonQuery();
        }

        public int CountActive()
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Members WHERE IsActive = 1;";
            return Convert.ToInt32(command.ExecuteScalar());
        }

        private static void BindMember(DbCommand command, Member member)
        {
            command.AddParameter("@first", member.FirstName.Trim());
            command.AddParameter("@last", member.LastName.Trim());
            command.AddParameter("@email", member.Email.Trim());
            command.AddParameter("@phone", member.Phone.Trim());
            command.AddParameter("@dob", member.DateOfBirth.ToDbDate());
            command.AddParameter("@type", member.MembershipType.ToString());
            command.AddParameter("@active", member.IsActive ? 1 : 0);
        }

        private static Member Map(DbDataReader reader) => new()
        {
            MemberId = reader.GetIntValue("MemberId"),
            FirstName = reader.GetStringValue("FirstName"),
            LastName = reader.GetStringValue("LastName"),
            Email = reader.GetStringValue("Email"),
            Phone = reader.GetStringValue("Phone"),
            DateOfBirth = reader.GetDateValue("DateOfBirth"),
            MembershipType = Enum.Parse<MembershipType>(reader.GetStringValue("MembershipType")),
            JoinDate = reader.GetDateValue("JoinDate"),
            IsActive = reader.GetIntValue("IsActive") == 1
        };
    }
}
