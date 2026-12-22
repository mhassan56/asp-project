using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using my_web_app.Data;
using my_web_app.Dto;
using my_web_app.Models;

namespace my_web_app.Controllers
{
    public class AuthController(AppDbContext _context) : Controller
    {
        // Built into ASP.NET Core: salted PBKDF2 hashing
        private readonly PasswordHasher<User> _passwordHasher = new();

        public IActionResult Login()
        {
            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            return View();
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(UserDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.Username) || string.IsNullOrEmpty(dto.Email) || string.IsNullOrEmpty(dto.Password))
            {
                ViewBag.ErrorMessage = "Kindly Fill All The Details";
                return View("Register");
            }

            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (existingUser == null)
            {
                var user = new User
                {
                    Email = dto.Email,
                    Username = dto.Username
                };

                // Store only the hash, never the plain password
                user.Password = _passwordHasher.HashPassword(user, dto.Password);

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }
            else
            {
                ViewBag.ErrorMessage = "User with this email already exist."; //Controller -> view
                return View("Register");

            }
            TempData["SuccessMessage"] = "User created Successfully. Please Login";
            return RedirectToAction("Login");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> loginUser(UserDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.Email) || string.IsNullOrEmpty(dto.Password))
            {
                ViewBag.ErrorMessage = "Kindly Fill All The Details";
                return View("Login");
            }

            var isUserExist = await _context.Users.FirstOrDefaultAsync(x => x.Email == dto.Email);
            if (isUserExist == null)
            {
                ViewBag.ErrorMessage = "User with this email does'nt exist";
                return View("login");
            }
            else
            {
                var result = VerifyPassword(isUserExist, dto.Password);

                if (result == PasswordVerificationResult.Failed)
                {
                    ViewBag.ErrorMessage = "Incorrect Password";
                    return View("login");
                }

                // The hash uses older settings: replace it with a stronger one
                if (result == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    isUserExist.Password = _passwordHasher.HashPassword(isUserExist, dto.Password);
                    await _context.SaveChangesAsync();
                }

                return RedirectToAction("Index", "Dashboard");
            }
        }

        private PasswordVerificationResult VerifyPassword(User user, string enteredPassword)
        {
            try
            {
                return _passwordHasher.VerifyHashedPassword(user, user.Password, enteredPassword);
            }
            catch (FormatException)
            {
                // Old accounts saved as plain text are not valid hashes
                return PasswordVerificationResult.Failed;
            }
        }
    }
}