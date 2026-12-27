namespace MeetSync.Contracts.Security;

public static class MeetSyncRoles
{
    public const string Tenant = "Tenant";
    public const string CleaningStaff = "CleaningStaff";
    public const string Administrator = "Administrator";
}

public static class MeetSyncPolicies
{
    public const string TenantOnly = "TenantOnly";
    public const string CleaningStaffOnly = "CleaningStaffOnly";
    public const string AdministratorOnly = "AdministratorOnly";
    public const string AuthenticatedUser = "AuthenticatedUser";
    public const string DoorUnlockEligible = "DoorUnlockEligible";
}
