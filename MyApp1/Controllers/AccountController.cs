using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.Extensions.Configuration.UserSecrets;
using MyApp1.Migrations;
using MyApp1.Models;
using MyApp1.Services.Interfaces;
using MyApp1.ViewModels;
using System.Runtime.InteropServices.Marshalling;
using System.Security.Claims;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace MyApp1.Controllers
{
    public class AccountController : Controller
    {

        private readonly SignInManager<UserM> _signInManager;
        private readonly UserManager<UserM> _userManager;

        private readonly IEmailSenderService _emailSenderService;

        public AccountController(SignInManager<UserM> signInManager, UserManager<UserM> userManager, IEmailSenderService emailSenderService)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _emailSenderService = emailSenderService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (TempData["RateLimitError"] is string errorMessage)
            {
                ModelState.AddModelError(string.Empty, errorMessage);
            }

            return View();
        }

        [HttpPost]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var normEmail = model.Email.ToLower();

                var result = await _signInManager.PasswordSignInAsync(normEmail, model.Password, isPersistent: model.RememberMe, lockoutOnFailure: true);

                if (result.IsNotAllowed)
                {
                    ModelState.AddModelError("Email", "Email not verified yet!");
                    ViewBag.VerifyVisibility = true;
                    return View(model);
                }

                if (result.Succeeded)
                {
                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    var user = await _userManager.FindByEmailAsync(normEmail);

                    if (user != null && result.IsLockedOut)
                    {
                        await _userManager.GetLockoutEndDateAsync(user);
                        ModelState.AddModelError("", "Too many attempts, try later!");
                    }
                    else
                    {
                        ModelState.AddModelError("", "Incorrect e-mail or password.");
                    }
                    return View(model);
                }
            }
            return View(model);
        }

        

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model) {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Email))
            {
                ModelState.AddModelError("Email", "Email is necessary!");
                return View(model);
            }

            var normEmail = model.Email.Trim().ToLower();

            bool exists = await _userManager.Users.Where(u => u.Email == normEmail).AnyAsync();

            if (exists)
            {
                ModelState.AddModelError("Email", "Email già registrata!");
                return View(model);
            }

            UserM user = new UserM
            {
                FullName = $"{model.Name} {model.Surname}",
                Email = model.Email,
                UserName = model.Email
            };



            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                return RedirectToAction("Login", "Account");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
            return View(model);

        }


        public IActionResult VerifyEmail()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
        {
            if(ModelState.IsValid)
            {
                var user = await _userManager.FindByNameAsync(model.Email);

                if(user == null)
                {
                    ModelState.AddModelError("", "Something is wrong!");
                    return View(model);
                }
                else
                {
                    ViewBag.Token = "Email";
                    return RedirectToAction("Token", "Account", new { username = user.UserName });
                }
            }
            return View(model);
        }

        public IActionResult ChangePassword(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("VerifyEmail", "Account");
            }
            return View(new ChangePasswordViewModel { Email = username });
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByNameAsync(model.Email);

                if(user != null)
                {
                    var result = await _userManager.RemovePasswordAsync(user);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddPasswordAsync(user, model.NewPassword);
                        return RedirectToAction("Login", "Account");
                    }
                    else
                    {
                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError("", error.Description);
                        }
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Email not found!");
                    return View(model);
                }
            }
            else
            {
                ModelState.AddModelError("", "Something went wrong, try again");
                return View(model);
            }
            return View(model); 
        }
    }
}
