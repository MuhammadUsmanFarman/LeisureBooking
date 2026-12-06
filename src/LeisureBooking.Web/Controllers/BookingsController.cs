using System.Data.Common;
using LeisureBooking.Web.Models;
using LeisureBooking.Web.Services;
using LeisureBooking.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LeisureBooking.Web.Controllers
{
    /// <summary>
    /// Feature 2: Class Booking. Shows the timetable, books members onto classes
    /// and cancels bookings.
    /// </summary>
    public class BookingsController : Controller
    {
        private readonly IBookingService _bookingService;
        private readonly IMemberService _memberService;
        private readonly ILogger<BookingsController> _logger;

        public BookingsController(IBookingService bookingService, IMemberService memberService,
            ILogger<BookingsController> logger)
        {
            _bookingService = bookingService;
            _memberService = memberService;
            _logger = logger;
        }

        // GET: /Bookings  (class timetable)
        public IActionResult Index(int days = 14)
        {
            days = Math.Clamp(days, 1, 28);
            var model = new TimetableViewModel
            {
                Days = days,
                ClassesByDay = _bookingService.GetTimetable(days)
                    .GroupBy(c => c.StartTime.Date)
                    .ToList()
            };
            return View(model);
        }

        // GET: /Bookings/Book/3
        public IActionResult Book(int id, int? memberId)
        {
            BookClassViewModel? model = BuildBookModel(id, memberId);
            return model is null ? NotFound() : View(model);
        }

        // POST: /Bookings/Book/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Book(int id, BookClassViewModel form)
        {
            if (form.MemberId is null)
            {
                ModelState.AddModelError(nameof(form.MemberId), "Select a member to book.");
            }
            else
            {
                OperationResult result = RunSafely(() => _bookingService.Book(form.MemberId.Value, id));
                if (result.Success)
                {
                    TempData["Success"] = result.Message;
                    return RedirectToAction(nameof(Book), new { id });
                }
                ModelState.AddModelError(string.Empty, result.Message);
            }

            BookClassViewModel? model = BuildBookModel(id, form.MemberId);
            return model is null ? NotFound() : View(model);
        }

        // POST: /Bookings/Cancel/12
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id, string? returnUrl)
        {
            OperationResult result = RunSafely(() => _bookingService.Cancel(id));
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction(nameof(Index));
        }

        private BookClassViewModel? BuildBookModel(int classId, int? memberId)
        {
            FitnessClass? fitnessClass = _bookingService.GetClass(classId);
            if (fitnessClass is null)
            {
                return null;
            }

            return new BookClassViewModel
            {
                FitnessClass = fitnessClass,
                MemberId = memberId,
                Attendees = _bookingService.GetAttendees(classId),
                Members = _memberService.Search(null, null, includeInactive: false)
                    .Select(m => new SelectListItem($"{m.FullName} ({m.MembershipType})", m.MemberId.ToString()))
            };
        }

        /// <summary>
        /// Converts unexpected database errors into a friendly message and logs the detail.
        /// </summary>
        private OperationResult RunSafely(Func<OperationResult> action)
        {
            try
            {
                return action();
            }
            catch (DbException ex)
            {
                _logger.LogError(ex, "Database error in BookingsController");
                return OperationResult.Fail("The booking could not be saved. Please try again.");
            }
        }
    }
}
