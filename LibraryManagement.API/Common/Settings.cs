namespace LibraryManagement.API.Common;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "LibraryManagement.API";
    public string Audience { get; set; } = "LibraryManagement.Clients";
    public int ExpiryMinutes { get; set; } = 60;
}

/// <summary>Tunable library business rules (appsettings "Library" section).</summary>
public class LibrarySettings
{
    public const string SectionName = "Library";

    public int MaxActiveLoans { get; set; } = 5;
    public int LoanDays { get; set; } = 14;
    public int MaxRenewals { get; set; } = 2;
    public decimal FinePerDay { get; set; } = 5m;
    public int ReservationHoldDays { get; set; } = 3;
    public int MembershipYears { get; set; } = 1;
}
