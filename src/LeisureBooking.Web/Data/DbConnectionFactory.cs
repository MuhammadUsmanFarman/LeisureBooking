using System.Data.Common;
using Microsoft.Data.Sqlite;

namespace LeisureBooking.Web.Data
{
    /// <summary>
    /// Creates open database connections. Repositories depend on this interface
    /// rather than a concrete provider, so the database engine can be swapped
    /// (e.g. SQLite to SQL Server) by changing a single class.
    /// </summary>
    public interface IDbConnectionFactory
    {
        DbConnection CreateOpenConnection();
    }

    /// <summary>
    /// SQLite implementation. Foreign key enforcement is switched on for every
    /// connection because SQLite disables it by default.
    /// </summary>
    public class SqliteConnectionFactory : IDbConnectionFactory
    {
        private readonly string _connectionString;

        public SqliteConnectionFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        public DbConnection CreateOpenConnection()
        {
            DbConnection connection = new SqliteConnection(_connectionString);
            connection.Open();

            using DbCommand pragma = connection.CreateCommand();
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            pragma.ExecuteNonQuery();

            return connection;
        }
    }
}
