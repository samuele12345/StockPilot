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
using ZXing.Aztec.Internal;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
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

        [HttpGet]
        public IActionResult ConfirmEmailSuccess()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ResetPasswordSuccess()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Token()
        {
            ViewBag.TokenType = TempData["TokenType"];
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ChangePassword(string userId, string token, VerifyEmailViewModel model)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null || user.Email == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError("", "Verification error, retry");
                
                return View(new VerifyEmailViewModel { Email = user.Email});
            }

            return View(new ChangePasswordViewModel { Email = user.Email, Token = token});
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
                FullName = $"{model.Name.TrimStart().TrimEnd()} {model.Surname.TrimStart().TrimEnd()}",
                Email = normEmail,
                UserName = normEmail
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


        public IActionResult VerifyEmail(string email, bool password = false)
        {
            if (password)
            {
                ViewBag.TokenType = "Password";
                return View();
            }
            else
            {
                ViewBag.TokenType = "Email";
                var model = new VerifyEmailViewModel
                {
                    Email = email
                };

                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model, bool password = false)
        {
            if (password)
            {
                if (ModelState.IsValid)
                {
                    var normEmail = model.Email.ToLower().Trim();
                    var user = await _userManager.FindByEmailAsync(normEmail);

                    if (user == null)
                    {
                        ModelState.AddModelError("", "Something is wrong!");
                        ViewBag.TokenType = "Password";
                        return View(model);
                    }
                    else
                    {
                        var indSpace = user.FullName.IndexOf(" ");
                        var firstName = indSpace > 0 ? user.FullName.Substring(0, indSpace) : user.FullName;
                        var subj = "Change your password!";

                        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                        var link = Url.Action(
                                controller: "Account",
                                action: "ChangePassword",
                                values: new { userId = user.Id, token = token, model = model },
                                protocol: Request.Scheme
                            );

                        var htmlMess = $@"
                            <p>Hello {firstName},</p>
                            <p>Here's your password changing token!</p>
                            <p>Click <a href='{link}'>here</a> to change your password,</p>
                            <p>have a nice day from <b>StockPilot</b> team.</p>
                        ";

                        await _emailSenderService.MailSender(normEmail, subj, htmlMess);
                        TempData["TokenType"] = "Password";
                        return RedirectToAction("Token", "Account");
                    }
                }
                else
                {
                    ModelState.AddModelError("Email", "Invalid Email!");
                    ViewBag.TokenType = "Password";
                    return View(model);
                }
            }
            else
            {
                if (ModelState.IsValid)
                {
                    var normEmail = model.Email.ToLower().Trim();
                    var user = await _userManager.FindByEmailAsync(normEmail);

                    if (user == null)
                    {
                        ModelState.AddModelError("", "Something is wrong!");
                        return View(model);
                    }
                    else
                    {
                        if (user.EmailConfirmed)
                        {
                            ModelState.AddModelError("Email", "Email already confirmed!");
                            return View(model);
                        }

                        var indSpace = user.FullName.IndexOf(" ");
                        var firstName = indSpace > 0 ? user.FullName.Substring(0, indSpace) : user.FullName;
                        var subj = "Verify your email!";

                        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                        var link = Url.Action(
                                controller: "Account",
                                action: "EmailConfirmation",
                                values: new { userId = user.Id, token = token, model = model },
                                protocol: Request.Scheme
                            );

                        var htmlMess = $@"
                            <p>Hello {firstName},</p>
                            <p>Thank you so much for your registration!</p>
                            <p>Click <a href='{link}'>here</a> to verify your email,</p>
                            <p>have a nice day from <b>StockPilot</b> team.</p>
                        ";

                        await _emailSenderService.MailSender(normEmail, subj, htmlMess);
                        TempData["TokenType"] = "Email";
                        return RedirectToAction("Token", "Account");
                    }
                }
                else
                {
                    ModelState.AddModelError("Email", "Invalid Email!");
                    ViewBag.TokenType = "Email";
                    return View(model);
                }
            }
        }

        

        [HttpGet]
        public async Task<IActionResult> EmailConfirmation(string userId, string token, VerifyEmailViewModel model)
        {
            if(string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError("", "Verification Error");
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(userId);

            if(user == null)
            {
                return NotFound();
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: false);
                return View("ConfirmEmailSuccess");
            }

            ModelState.AddModelError("", "Confirmation Error");
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.NewPassword))
            {
                ModelState.AddModelError("NewPassword", "NewPassword is required!");
                return View(model);
            }

            if(model.NewPassword != model.ConfirmNewPassword)
            {
                ModelState.AddModelError("NewPassword", "Passwords do not match!");
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                ViewBag.TokenType = "Password";
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                return RedirectToAction("ResetPasswordSuccess", "Account");
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);

            if (result.Succeeded)
            {
                return RedirectToAction("ResetPasswordSuccess", "Account");
            }

            foreach(var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            ModelState.AddModelError("", "Confirmation Error");
            return View(model);
        }
    }
}
