using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DBPulse.Filters;

/// <summary>
/// Oturum kontrolüne ek olarak kullanıcının yönetici (IsManager) olmasını şart koşar.
/// Oturum yoksa SessionAuthorize gibi davranır; yönetici olmayan kullanıcı
/// Obje Analizi sayfasına yönlendirilir, Ajax isteklerinde 403 döner.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class ManagerAuthorizeAttribute : SessionAuthorizeAttribute
{
    public static bool IsManager(HttpContext httpContext) =>
        string.Equals(httpContext.Session.GetString(SessionKeys.IsManager), bool.TrueString, StringComparison.OrdinalIgnoreCase);

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        base.OnActionExecuting(context);
        if (context.Result != null || IsManager(context.HttpContext))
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
                isSuccess = false,
                errorMessage = "Bu işlem için yetkiniz bulunmamaktadır."
            })
            { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        context.Result = new RedirectToActionResult("Index", "ObjectAnalysis", null);
    }
}
