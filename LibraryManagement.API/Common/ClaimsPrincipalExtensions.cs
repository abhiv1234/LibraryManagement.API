using System.Security.Claims;

namespace LibraryManagement.API.Common;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedException("Authentication is required.");
    }

    public static bool IsStaff(this ClaimsPrincipal user) =>
        user.IsInRole(Constants.Roles.Admin) || user.IsInRole(Constants.Roles.Librarian);
}
