using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;

namespace Kama;

/// <summary>Управление сеансом игрока.</summary>
public sealed class AccountController(
    ProfileService profiles,
    SignInManager<IdentityUser> signIn) : Controller
{
    /// <summary>Форма авторизации.</summary>
    public IActionResult Login() => View("Access", false);

    /// <summary>Форма регистрации.</summary>
    public IActionResult Register() => View("Access", true);

    /// <summary>Отказ в доступе к администрированию.</summary>
    public IActionResult Denied() => StatusCode(403, "Нет доступа");

    /// <summary>Принимает только имя и пароль.</summary>
    [HttpPost]
    public async Task<IActionResult> Enter(
        string name, string password, bool create)
    {
        if (!ModelState.IsValid || string.IsNullOrEmpty(name)
            || !Regex.IsMatch(name, @"\A[\p{L}\d_-]{3,24}\z")
            || string.IsNullOrEmpty(password) || password.Length > 128)
        {
            ViewBag.Error = "Проверьте имя и пароль.";
            return View("Access", create);
        }
        if (create)
        {
            IdentityUser? user = await profiles.RegisterAsync(name, password);
            if (user == null)
            {
                ViewBag.Error = "Имя занято или пароль слишком простой.";
                return View("Access", true);
            }
            await signIn.SignInAsync(user, false);
        }
        else
        {
            Microsoft.AspNetCore.Identity.SignInResult result =
                await signIn.PasswordSignInAsync(name, password, false, true);
            if (!result.Succeeded)
            {
                ViewBag.Error = result.IsLockedOut
                    ? "Слишком много попыток. Подождите пять минут."
                    : "Неверное имя или пароль.";
                return View("Access", false);
            }
        }
        return Redirect("/Home/Rivers");
    }

    /// <summary>Изменяет собственное имя после проверки пароля.</summary>
    [HttpPost, Authorize]
    public async Task<IActionResult> Rename(
        string name, string password)
    {
        IdentityUser? user = await signIn.UserManager.GetUserAsync(User);
        TempData["Notice"] = "Проверьте имя и текущий пароль.";
        if (user != null && ModelState.IsValid
            && Regex.IsMatch(name, @"\A[\p{L}\d_-]{3,24}\z")
            && (await signIn.CheckPasswordSignInAsync(
                user, password, true)).Succeeded)
        {
            IdentityResult result = await signIn.UserManager
                .SetUserNameAsync(user, name);
            if (result.Succeeded)
            {
                await signIn.RefreshSignInAsync(user);
                TempData["Notice"] = "Имя обновлено.";
            }
            else
            {
                TempData["Notice"] = "Имя недоступно.";
            }
        }
        return Redirect("/Home/Settings");
    }

    /// <summary>Завершает текущий сеанс.</summary>
    [HttpPost]
    public async Task<IActionResult> Exit()
    {
        await signIn.SignOutAsync();
        return Redirect("/");
    }
}
