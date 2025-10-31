using SafeScribe.API.Services;
using System.IdentityModel.Tokens.Jwt;

namespace SafeScribe.API.Middleware
{
    public class JwtBlacklistMiddleware
    {
        private readonly RequestDelegate _next;

        public JwtBlacklistMiddleware(RequestDelegate next) => _next = next;

        public async Task Invoke(HttpContext context, ITokenBlacklistService blacklistService)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var jti = context.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                if (jti != null && await blacklistService.IsBlacklistedAsync(jti))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsync("Token inválido.");
                    return;
                }
            }

            await _next(context);
        }
    }
}