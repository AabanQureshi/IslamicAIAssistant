namespace IslamCopilot.ServiceContracts.Features.Rbac;

/// <summary>
/// Module permission constants for dynamic RBAC. Each maps to an added authorization
/// policy ("content", "seo", ...) backed by a DB grant row in RolePermission. Admin role
/// implicitly holds all of them (bypass in ModulePermissionHandler).
/// </summary>
public static class PermissionCatalog
{
    public const string Dashboard = "dashboard";
    public const string Content = "content";
    public const string Seo = "seo";
    public const string Users = "users";
    public const string Roles = "roles";
    public const string Plans = "plans";
    public const string Promotions = "promotions";
    public const string Ingestion = "ingestion";
    public const string Audit = "audit";
    public const string Feedback = "feedback";
    public const string Subscriptions = "subscriptions";
    public const string Referrals = "referrals";
    public const string Settings = "settings";

    public static readonly string[] All =
    [
        Dashboard, Content, Seo, Users, Roles, Plans, Promotions,
        Ingestion, Audit, Feedback, Subscriptions, Referrals, Settings
    ];

    /// <summary>Human-readable module names for the admin Roles editor.</summary>
    public static string Label(string permission) => permission switch
    {
        Dashboard => "Overview",
        Content => "Content (Landing / Terms / Privacy)",
        Seo => "SEO",
        Users => "Users",
        Roles => "Roles & Permissions",
        Plans => "Plans",
        Promotions => "Promotions",
        Ingestion => "Ingestion",
        Audit => "Audit Log",
        Feedback => "Feedback",
        Subscriptions => "Subscriptions & Credit Usage",
        Referrals => "Referrals",
        Settings => "Settings",
        _ => permission
    };
}