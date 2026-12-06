using System.Data.Common;
using LeisureBooking.Web.Models;
using LeisureBooking.Web.Services;
using LeisureBooking.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LeisureBooking.Web.Controllers
{
    /// <summary>
    /// Feature 1: Member Management. Handles listing, searching, registering,
    /// editing, and deactivating or reactivating members.
    /// </summary>
    public class MembersController : Controller
    {
        private readonly IMemberService _memberService;
        private readonly IBookingService _bookingService;
        private readonly IClock _clock;
        private readonly ILogger<MembersController> _logger;

        public MembersController(IMemberService memberService, IBookingService bookingService, IClock clock,
            ILogger<MembersController> logger)
        {
            _memberService = memberService;
            _bookingService = bookingService;
            _clock = clock;
            _logger = logger;
        }

        // GET: /Members
        public IActionResult Index(string? searchTerm, MembershipType? membershipType, bool includeInactive = false)
        {
            var model = new MemberIndexViewModel
            {
                Members = _memberService.Search(searchTerm, membershipType, includeInactive),
                SearchTerm = searchTerm,
                MembershipType = membershipType,
                IncludeInactive = includeInactive
            };
            return View(model);
        }

        // GET: /Members/Details/5
        public IActionResult Details(int id)
        {
            Member? member = _memberService.GetById(id);
            if (member is null)
            {
                return NotFound();
            }

            DateTime now = _clock.Now;
            IReadOnlyList<Booking> bookings = _bookingService.GetMemberBookings(id);
            var model = new MemberDetailsViewModel
            {
                Member = member,
                Age = MemberService.CalculateAge(member.DateOfBirth, now.Date),
                BookingWindowDays = BookingService.GetBookingWindowDays(member.MembershipType),
                UpcomingBookings = bookings
                    .Where(b => b.Status == BookingStatus.Confirmed && b.ClassStart > now)
                    .OrderBy(b => b.ClassStart).ToList(),
                PastAndCancelledBookings = bookings
                    .Where(b => b.Status == BookingStatus.Cancelled || b.ClassStart <= now).ToList()
            };
            return View(model);
        }

        // GET: /Members/Create
        public IActionResult Create()
        {
            return View(new Member { DateOfBirth = _clock.Now.Date.AddYears(-25) });
        }

        // POST: /Members/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Member member)
        {
            if (!ModelState.IsValid)
            {
                return View(member);
            }

            OperationResult result = RunSafely(() => _memberService.Register(member));
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(member);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Details), new { id = result.Id });
        }

        // GET: /Members/Edit/5
        public IActionResult Edit(int id)
        {
            Member? member = _memberService.GetById(id);
            return member is null ? NotFound() : View(member);
        }

        // POST: /Members/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Member member)
        {
            if (id != member.MemberId)
            {
                return BadRequest();
            }

            Member? existing = _memberService.GetById(id);
            if (existing is null)
            {
                return NotFound();
            }

            // Status and join date are managed by their own actions, not the edit form.
            member.IsActive = existing.IsActive;
            member.JoinDate = existing.JoinDate;

            if (!ModelState.IsValid)
            {
                return View(member);
            }

            OperationResult result = RunSafely(() => _memberService.Update(member));
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(member);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Members/Deactivate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Deactivate(int id)
        {
            SetMessage(RunSafely(() => _memberService.Deactivate(id)));
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Members/Reactivate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reactivate(int id)
        {
            SetMessage(RunSafely(() => _memberService.Reactivate(id)));
            return RedirectToAction(nameof(Details), new { id });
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
                _logger.LogError(ex, "Database error in MembersController");
                return OperationResult.Fail("The database could not be updated. Please try again.");
            }
        }

        private void SetMessage(OperationResult result)
        {
            TempData[result.Success ? "Success" : "Error"] = result.Message;
        }
    }
}
