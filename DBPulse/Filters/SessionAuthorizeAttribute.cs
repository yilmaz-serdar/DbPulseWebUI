using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DBPulse.Filters;

/// <summary>
/// Session'da kullanıcı yoksa isteği Login sayfasına yönlendirir.
/// Ajax isteklerinde yönlendirme yerine 401 döner; önyüz bu durumda Login sayfasına gider.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SessionAuthorizeAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var userId = context.HttpContext.Session.GetString(SessionKeys.UserId);
        if (!string.IsNullOrEmpty(userId))
        {
            return;
        }

        var isAjax = string.Equals(
            context.HttpContext.Request.Headers["X-Requested-With"],
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);

        if (isAjax)
        {
            context.Result = new JsonResult(new
            {
                returnCode = 401,
                returnMessage = "Oturumunuz sona erdi. Lütfen tekrar giriş yapın.",
                redirectUrl = "/Login/Index"
            })
            { StatusCode = StatusCodes.Status401Unauthorized };
            return;
        }

        context.Result = new RedirectToActionResult("Index", "Login", null);
    }
}
