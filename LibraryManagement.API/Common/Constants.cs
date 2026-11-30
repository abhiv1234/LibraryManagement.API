namespace LibraryManagement.API.Common;

public static class Constants
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Librarian = "Librarian";
        public const string Member = "Member";

        /// <summary>Comma separated list usable in [Authorize(Roles = ...)].</summary>
        public const string Staff = Admin + "," + Librarian;

        public static readonly string[] All = [Admin, Librarian, Member];
    }

    public static class Policies
    {
        public const string AuthRateLimit = "auth";
    }
}
