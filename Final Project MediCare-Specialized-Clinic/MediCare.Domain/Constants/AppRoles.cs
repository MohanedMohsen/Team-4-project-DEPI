namespace MediCare.Domain.Constants;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Doctor = "Doctor";
    public const string Reception = "Reception";

    public static readonly string[] All = [Admin, Doctor, Reception];
}
