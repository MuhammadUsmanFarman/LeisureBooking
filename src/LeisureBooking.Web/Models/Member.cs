using System.ComponentModel.DataAnnotations;

namespace LeisureBooking.Web.Models
{
    /// <summary>
    /// A registered member of the leisure centre (Feature 1: Member Management).
    /// Data annotations drive both server-side and client-side form validation.
    /// </summary>
    public class Member
    {
        public int MemberId { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50, ErrorMessage = "First name must be 50 characters or fewer.")]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50, ErrorMessage = "Last name must be 50 characters or fewer.")]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^(\+44\s?7\d{3}|07\d{3})\s?\d{3}\s?\d{3}$",
            ErrorMessage = "Enter a valid UK mobile number, e.g. 07700 900123.")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Date of birth is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of birth")]
        public DateTime DateOfBirth { get; set; }

        [Display(Name = "Membership type")]
        public MembershipType MembershipType { get; set; } = MembershipType.Standard;

        [DataType(DataType.Date)]
        [Display(Name = "Join date")]
        public DateTime JoinDate { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public string FullName => $"{FirstName} {LastName}";
    }
}
