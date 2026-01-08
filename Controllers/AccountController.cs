using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<IdentityUser> _signInManager; 
        private readonly UserManager<IdentityUser> _userManager; 
        private readonly ApplicationDbContext _db;

        public AccountController(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            ApplicationDbContext db)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _db = db;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // Console.WriteLine($"=== LOGIN GET запит === ReturnUrl: {returnUrl}");
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl }); // !!!
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null) // !!!
        {
            returnUrl = model.ReturnUrl ?? returnUrl;

            // Console.WriteLine("=== LOGIN POST запит ===");
            // Console.WriteLine($"Отримано юзернейм: '{model.Username}' (length: {model.Username?.Length ?? 0})");
            // Console.WriteLine($"Отримано пароль: '{model.Password}' (length: {model.Password?.Length ?? 0})");
            // Console.WriteLine($"RememberMe чекбокс (зараз його вже нема, але можна додати): {model.RememberMe}");
            // Console.WriteLine($"ModelState.IsValid: {ModelState.IsValid}");

            if (!ModelState.IsValid)
            {
                // Console.WriteLine("=== MODELSTATE помилки ===");
                foreach (var state in ModelState)
                {
                    if (state.Value.Errors.Count > 0)
                    {
                        // Console.WriteLine($"Поле: {state.Key}");
                        foreach (var error in state.Value.Errors)
                        {
                            // Console.WriteLine($"  Помилка: {error.ErrorMessage}");
                        }
                    }
                }
                model.ReturnUrl = returnUrl;
                return View(model);
            }

            // Console.WriteLine("Спроба входу...");
            var result = await _signInManager.PasswordSignInAsync(
                model.Username!,
                model.Password!,
                model.RememberMe,
                lockoutOnFailure: true); // !!! блокування при невдалих спробах

            // Console.WriteLine($"SignIn Result - Succeeded: {result.Succeeded}");
            // Console.WriteLine($"SignIn Result - IsLockedOut: {result.IsLockedOut}");
            // Console.WriteLine($"SignIn Result - IsNotAllowed: {result.IsNotAllowed}");
            // Console.WriteLine($"SignIn Result - RequiresTwoFactor: {result.RequiresTwoFactor}");

            if (result.Succeeded)
            {
                // Console.WriteLine("Все добре, залогінилися!");
                var user = await _userManager.FindByNameAsync(model.Username!);
                if (user != null)
                {
                    var order = await _db.Orders
                        .Where(o => o.UserId == user.Id)
                        .OrderBy(o => o.Id)
                        .FirstOrDefaultAsync();

                    if (order != null)
                    {
                        // Console.WriteLine($"Редірект на замовлення{order.Id}");
                        return RedirectToAction("Details", "Orders", new { id = order.Id });
                    }
                }

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Login", "Account");
            }

            if (result.IsLockedOut)
            {
                // Console.WriteLine("Акаунт заблоковано");
                ModelState.AddModelError("", "Акаунт заблоковано через багато невдалих спроб.");
                return View(model);
            }

            // Console.WriteLine("Невірний логін або пароль");
            ModelState.AddModelError("", "Невірний логін або пароль");
            model.ReturnUrl = returnUrl;
            return View(model);
        }

        [HttpPost]
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> RedirectToUserOrder()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var order = await _db.Orders
                .Where(o => o.UserId == user.Id)
                .OrderBy(o => o.Id)
                .FirstOrDefaultAsync();

            if (order != null)
            {
                return RedirectToAction("Details", "Orders", new { id = order.Id });
            }

            return RedirectToAction("Login");
        }
    }
}