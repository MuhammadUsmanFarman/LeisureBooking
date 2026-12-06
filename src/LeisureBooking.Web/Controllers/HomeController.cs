using System.Diagnostics;
using LeisureBooking.Web.Data;
using LeisureBooking.Web.Models;
using LeisureBooking.Web.Services;
using LeisureBooking.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LeisureBooking.Web.Controllers
{
    /// <summary>
    /// Reception dashboard: headline figures and the next classes on the timetable.
    /// </summary>
    public class HomeController : Controller
    {
        private readonly IMemberRepository _members;
        private readonly IBookingRepository _bookings;
        private readonly IBookingService _bookingService;
        private readonly IClock _clock;

        public HomeController(IMemberRepository members, IBookingRepository bookings, IBookingService bookingService, IClock clock)
        {
            _members = members;
            _bookings = bookings;
            _bookingService = bookingService;
            _clock = clock;
        }

        public IActionResult Index()
        {
            IReadOnlyList<FitnessClass> upcoming = _bookingService.GetTimetable(14);
            var model = new DashboardViewModel
            {
                ActiveMembers = _members.CountActive(),
                UpcomingClasses = upcoming.Count,
                UpcomingBookings = _bookings.CountConfirmedSince(_clock.Now),
                NextClasses = upcoming.Take(5).ToList()
            };
            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
