namespace ComMP.Domain.IdentityAccess;

/// <summary>The permission catalog. Checks name a permission and a scope, never a role.</summary>
public static class Permissions
{
    public const string OrganizationManage = "Organization.Manage";
    public const string BranchSwitch = "Branch.Switch";
    public const string RolesManage = "Roles.Manage";
    public const string AuditRead = "Audit.Read";
    public const string SystemOperate = "System.Operate";

    public const string PeopleRead = "People.Read";
    public const string PeopleUpdate = "People.Update";
    public const string PeopleFollowUpWrite = "People.FollowUp.Write";
    public const string PeopleRestrictedNotesRead = "People.RestrictedNotes.Read";
    public const string PeoplePaymentSummaryRead = "People.PaymentSummary.Read";

    public const string EventManage = "Event.Manage";
    public const string CourseManage = "Course.Manage";
    public const string CourseTeach = "Course.Teach";

    public const string FinanceRead = "Finance.Read";
    public const string FinanceManage = "Finance.Manage";

    public const string ContentEdit = "Content.Edit";
    public const string ContentPublish = "Content.Publish";

    public static IReadOnlyList<string> All { get; } =
    [
        OrganizationManage, BranchSwitch, RolesManage, AuditRead, SystemOperate,
        PeopleRead, PeopleUpdate, PeopleFollowUpWrite, PeopleRestrictedNotesRead, PeoplePaymentSummaryRead,
        EventManage, CourseManage, CourseTeach,
        FinanceRead, FinanceManage,
        ContentEdit, ContentPublish,
    ];
}
