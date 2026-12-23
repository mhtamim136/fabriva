using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ExportDocTrackerPlatform.Guard
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class SessionAuthorizer : ActionFilterAttribute, IAsyncAuthorizationFilter
    {
        private readonly UserRole[] _allowedRoles;

        public SessionAuthorizer()
        {
            _allowedRoles = Array.Empty<UserRole>();
        }

        public SessionAuthorizer(params UserRole[] allowedRoles)
        {
            _allowedRoles = allowedRoles;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var session = context.HttpContext.Session;
            var email = session.GetString("email");
            var userIdRaw = session.GetString("userId");

            if (string.IsNullOrWhiteSpace(email) || !Guid.TryParse(userIdRaw, out _))
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Result = new JsonResult(new { message = "Unauthorized" })
                {
                    StatusCode = StatusCodes.Status401Unauthorized
                };
                return;
            }

            var currentUserService = context.HttpContext.RequestServices.GetService<ICurrentUserService>();
            if (currentUserService == null)
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Result = new JsonResult(new { message = "Authentication service unavailable" })
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
                return;
            }

            var currentUser = await currentUserService.GetCurrentUserAsync();
            if (currentUser == null || !currentUser.is_active)
            {
                session.Clear();
                context.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Result = new JsonResult(new { message = currentUser == null ? "Unauthorized" : "Account has been deactivated." })
                {
                    StatusCode = StatusCodes.Status401Unauthorized
                };
                return;
            }

            if (_allowedRoles.Length > 0 && !_allowedRoles.Contains(currentUser.role))
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Result = new JsonResult(new { message = "Forbidden: insufficient role permissions" })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
        }
    }
}
