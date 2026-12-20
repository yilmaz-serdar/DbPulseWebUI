using DBPulse.Filters;
using DBPulse.Models.Login;
using Microsoft.AspNetCore.Mvc;

namespace DBPulse.Controllers;

public class LoginController : Controller
{
    // Dummy doğrulama: bu sicil her zaman "hatalı şifre" döner (hata senaryosunu denemek için).
    private const string DummyInvalidUserId = "0000";

    // Dummy yetki: yalnızca bu siciller yönetici (IsManager = true) olarak döner.
    private static readonly HashSet<string> DummyManagerUserIds = new() { "1001", "1002", "9999" };

    [HttpGet]
    public IActionResult Index()
    {
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString(SessionKeys.UserId)))
        {
            return RedirectToAction("Index", "ObjectAnalysis");
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public JsonResult Authenticate(AuthenticateRequest request)
    {
        var userId = request.UserId?.Trim();

        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(request.UserPassword))
        {
            return Json(new AuthenticateResponse
            {
                ReturnCode = 1,
                ReturnMessage = "Sicil ve şifre alanları zorunludur."
            });
        }

        if (userId == DummyInvalidUserId)
        {
            return Json(new AuthenticateResponse
            {
                ReturnCode = 2,
                ReturnMessage = "Sicil veya şifre hatalı. Lütfen bilgilerinizi kontrol edin."
            });
        }

        // Dummy başarılı doğrulama
        var response = new AuthenticateResponse
        {
            ReturnCode = 0,
            ReturnMessage = "Giriş başarılı.",
            UserName = "Serdar",
            UserSurname = "Yılmaz",
            IsManager = DummyManagerUserIds.Contains(userId)
        };

        HttpContext.Session.SetString(SessionKeys.UserId, userId);
        HttpContext.Session.SetString(SessionKeys.UserName, response.UserName);
        HttpContext.Session.SetString(SessionKeys.UserSurname, response.UserSurname);
        HttpContext.Session.SetString(SessionKeys.IsManager, response.IsManager ? bool.TrueString : bool.FalseString);

        return Json(response);
    }

    [HttpGet]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Index));
    }
}
