# Riverside Leisure – Class Booking System (MOD003263)

ASP.NET Core MVC (.NET 10 LTS, C#) application with a SQLite database, built for the
MOD003263 Software Engineering case study.

**Individual contribution (Muhammad Usman Farman, SID 2514545):**

| Feature | What it does |
|---|---|
| **F1 – Member Management** | Register, search/filter, view, edit, deactivate and reactivate members, with validation (required fields, email format, UK mobile, minimum age 16, unique email). |
| **F2 – Class Booking** | Class timetable with live availability; book a member onto a class; cancel bookings. Enforces capacity, no double booking, no overlapping classes, membership booking windows (Premium 14 days, others 7 days) and no booking or cancelling after a class starts. |

## How to run

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) with Visual Studio 2026 or VS Code (C# Dev Kit).
2. Open `LeisureBooking.sln` in Visual Studio 2026 and press **F5**, or from a terminal:

```bash
dotnet run --project src/LeisureBooking.Web
```

On first start the app creates `leisurecentre.db` and loads sample data
(6 members, 3 instructors, 8 classes, 7 bookings). To reset the data, stop the app and delete `leisurecentre.db`.

## How to run the tests

```bash
dotnet test
```

46 automated tests: 35 unit tests for the services (using in-memory fakes and a fixed clock)
and 11 integration tests that run the real SQL against a temporary SQLite database.

## Project structure

```
src/LeisureBooking.Web
  Controllers/   HomeController, MembersController (F1), BookingsController (F2)
  Models/        Member, FitnessClass, Booking, enums, OperationResult
  ViewModels/    Data shaped for each view
  Views/         Razor views (Home, Members, Bookings, Shared)
  Services/      MemberService, BookingService (business rules), IClock
  Data/          Connection factory, schema and seed data, repositories (ADO.NET, parameterised SQL)
tests/LeisureBooking.Tests
  MemberServiceTests, BookingServiceTests, RepositoryIntegrationTests, TestDoubles
docs/schema.sql  Database schema
```

## Switching to SQL Server

All data access goes through `IDbConnectionFactory`. To use SQL Server, add a
`SqlServerConnectionFactory` using `Microsoft.Data.SqlClient`, register it in `Program.cs`,
and adapt `last_insert_rowid()` to `SCOPE_IDENTITY()`.
