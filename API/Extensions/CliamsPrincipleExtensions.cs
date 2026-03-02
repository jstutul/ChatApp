using System.Security.Claims;

namespace API.Extensions
{
    public static class CliamsPrincipleExtensions
    {
        public static string GetUserName(this ClaimsPrincipal user)
        {
            return user.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        }
        public static Guid GetUserId(this ClaimsPrincipal user)
            {
                return Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty);
        }
    }
}
