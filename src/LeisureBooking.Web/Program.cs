using LeisureBooking.Web.Data;
using LeisureBooking.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC and dependency injection registrations.
builder.Services.AddControllersWithViews();

string connectionString = builder.Configuration.GetConnectionString("LeisureDb")
    ?? "Data Source=leisurecentre.db";

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IDbConnectionFactory>(new SqliteConnectionFactory(connectionString));
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IClassRepository, ClassRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddSingleton<DatabaseInitialiser>();

var app = builder.Build();

// Create the database schema (and sample data) on first run.
app.Services.GetRequiredService<DatabaseInitialiser>()
    .Initialise(builder.Configuration.GetValue("SeedSampleData", true), DateTime.Now);

// HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
