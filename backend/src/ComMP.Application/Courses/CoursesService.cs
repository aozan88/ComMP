using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Domain.Common;
using ComMP.Domain.Courses;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Courses;

public sealed record CourseDto(
    Guid Id,
    string Title,
    string? Description,
    string? Schedule,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    int? Capacity,
    int ActiveEnrolments,
    string Status,
    Guid BranchId,
    string BranchName,
    Guid? SubOrganizationId,
    Guid? InstructorPersonId,
    string? InstructorName);

public sealed record SaveCourseRequest(
    string Title,
    string? Description,
    string? Schedule,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    int? Capacity,
    Guid BranchId,
    Guid? SubOrganizationId,
    Guid? InstructorPersonId);

public sealed record EnrolmentDto(Guid Id, Guid PersonId, string PersonName, string Status, DateTimeOffset EnrolledAtUtc);

public sealed record MyEnrolmentDto(Guid EnrolmentId, string Status, DateTimeOffset EnrolledAtUtc, CourseDto Course);

public sealed record EnrolRequest(Guid PersonId);

public sealed record ChangeEnrolmentRequest(string Status);

/// <summary>
/// Courses and enrolments (COURSE-01/02). An enrolment is course participation, not a relationship,
/// and grants no permissions (O-2). Instructors see and update their courses' rosters (Course.Teach).
/// </summary>
public sealed class CoursesService(IAppDbContext db, ICurrentUser user, AccessService access, OrganizationContext org, AuditLog audit)
{
    public static AccessScope ScopeOf(Course c) => new(c.OrganizationId, c.BranchId, c.SubOrganizationId, CourseId: c.Id);

    /// <summary>Open courses, for anyone (course discovery).</summary>
    public async Task<IReadOnlyList<CourseDto>> OpenAsync(CancellationToken ct)
    {
        var courses = await db.Courses.AsNoTracking().Where(c => c.Status == CourseStatus.Open)
            .OrderBy(c => c.StartsOn).ThenBy(c => c.Title).ToListAsync(ct).ConfigureAwait(false);
        return await ToDtosAsync(courses, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<MyEnrolmentDto>> MineAsync(CancellationToken ct)
    {
        var personId = user.RequirePersonId();
        var rows = await db.CourseEnrolments.AsNoTracking().Where(e => e.PersonId == personId)
            .Join(db.Courses.AsNoTracking(), e => e.CourseId, c => c.Id, (e, c) => new { e, c })
            .OrderBy(x => x.c.StartsOn).ToListAsync(ct).ConfigureAwait(false);
        var dtos = await ToDtosAsync(rows.Select(x => x.c).ToList(), ct).ConfigureAwait(false);
        return rows.Select((x, i) => new MyEnrolmentDto(x.e.Id, x.e.Status.ToString(), x.e.EnrolledAtUtc, dtos[i])).ToList();
    }

    /// <summary>Courses the caller manages or teaches.</summary>
    public async Task<IReadOnlyList<CourseDto>> StaffAsync(CancellationToken ct)
    {
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        var personId = user.RequirePersonId();
        var now = access.Now;
        if (!profile.HasAnywhere(Permissions.CourseManage, now) && !profile.HasAnywhere(Permissions.CourseTeach, now))
        {
            throw new ForbiddenException(Permissions.CourseManage);
        }

        var courses = await db.Courses.AsNoTracking().OrderBy(c => c.StartsOn).ToListAsync(ct).ConfigureAwait(false);
        var mine = courses.Where(c => c.InstructorPersonId == personId
            || profile.Has(Permissions.CourseManage, ScopeOf(c), now) || profile.Has(Permissions.CourseTeach, ScopeOf(c), now)).ToList();
        return await ToDtosAsync(mine, ct).ConfigureAwait(false);
    }

    public async Task<CourseDto> CreateAsync(SaveCourseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        if (!await db.Branches.AnyAsync(b => b.Id == request.BranchId && b.OrganizationId == organizationId, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "Unknown branch.");
        }

        var id = Guid.CreateVersion7();
        await access.RequireAsync(Permissions.CourseManage, new AccessScope(organizationId, request.BranchId, request.SubOrganizationId, CourseId: id), ct)
            .ConfigureAwait(false);
        await RequireStaffAsync(request.InstructorPersonId, ct).ConfigureAwait(false);
        var course = new Course(id, organizationId, request.BranchId, request.SubOrganizationId, request.Title, request.Description, request.Schedule,
            request.StartsOn, request.EndsOn, request.Capacity, request.InstructorPersonId, access.Now);
        db.Courses.Add(course);
        await audit.RecordAsync("course.created", "Course", course.Id, null, ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await ToDtosAsync([course], ct).ConfigureAwait(false))[0];
    }

    public async Task<CourseDto> UpdateAsync(Guid courseId, SaveCourseRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var course = await CourseAsync(courseId, Permissions.CourseManage, ct).ConfigureAwait(false);
        await RequireStaffAsync(request.InstructorPersonId, ct).ConfigureAwait(false);
        course.Update(request.Title, request.Description, request.Schedule, request.StartsOn, request.EndsOn, request.Capacity, request.InstructorPersonId);
        await audit.RecordAsync("course.updated", "Course", course.Id, null, ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await ToDtosAsync([course], ct).ConfigureAwait(false))[0];
    }

    public async Task<IReadOnlyList<EnrolmentDto>> RosterAsync(Guid courseId, CancellationToken ct)
    {
        await CourseAsync(courseId, null, ct).ConfigureAwait(false);
        var rows = await db.CourseEnrolments.AsNoTracking().Where(e => e.CourseId == courseId)
            .OrderBy(e => e.Status).ThenBy(e => e.EnrolledAtUtc)
            .Select(e => new { e, Name = db.People.Where(p => p.Id == e.PersonId).Select(p => p.GivenName + " " + p.FamilyName).FirstOrDefault() })
            .ToListAsync(ct).ConfigureAwait(false);
        return rows.Select(x => new EnrolmentDto(x.e.Id, x.e.PersonId, x.Name ?? string.Empty, x.e.Status.ToString(), x.e.EnrolledAtUtc)).ToList();
    }

    public async Task<EnrolmentDto> EnrolAsync(Guid courseId, EnrolRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var course = await CourseAsync(courseId, Permissions.CourseManage, ct).ConfigureAwait(false);
        if (course.Status != CourseStatus.Open)
        {
            throw new DomainException("conflict", "The course is not open for enrolment.");
        }

        if (!await db.People.AnyAsync(p => p.Id == request.PersonId, ct).ConfigureAwait(false))
        {
            throw new NotFoundException("Person");
        }

        var current = await db.CourseEnrolments.Where(e => e.CourseId == courseId).ToListAsync(ct).ConfigureAwait(false);
        if (current.Exists(e => e.PersonId == request.PersonId && e.IsCurrent))
        {
            throw new DomainException("conflict", "This person is already enrolled.");
        }

        if (course.Capacity is { } cap && current.Count(e => e.Status == EnrolmentStatus.Active) >= cap)
        {
            throw new DomainException("conflict", "The course is full.");
        }

        var enrolment = new CourseEnrolment(Guid.CreateVersion7(), courseId, request.PersonId, access.Now, user.RequirePersonId());
        db.CourseEnrolments.Add(enrolment);
        await audit.RecordAsync("course.enrolled", "Course", courseId, $"person={request.PersonId}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await RosterAsync(courseId, ct).ConfigureAwait(false)).First(e => e.Id == enrolment.Id);
    }

    public async Task<EnrolmentDto> ChangeEnrolmentAsync(Guid courseId, Guid enrolmentId, ChangeEnrolmentRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        await CourseAsync(courseId, null, ct).ConfigureAwait(false);
        if (!Enum.TryParse<EnrolmentStatus>(request.Status, out var status) || !Enum.IsDefined(status))
        {
            throw new DomainException("validation", "Unknown enrolment status.");
        }

        var enrolment = await db.CourseEnrolments.SingleOrDefaultAsync(e => e.Id == enrolmentId && e.CourseId == courseId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Enrolment");
        enrolment.ChangeStatus(status, access.Now);
        await audit.RecordAsync("course.enrolment.changed", "Course", courseId, $"enrolment={enrolmentId} status={status}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await RosterAsync(courseId, ct).ConfigureAwait(false)).First(e => e.Id == enrolmentId);
    }

    /// <summary>Loads a course the caller may work on: with <paramref name="permission"/>, or (null) Course.Manage or Course.Teach.</summary>
    private async Task<Course> CourseAsync(Guid courseId, string? permission, CancellationToken ct)
    {
        var course = await db.Courses.SingleOrDefaultAsync(c => c.Id == courseId, ct).ConfigureAwait(false) ?? throw new NotFoundException("Course");
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        var now = access.Now;
        var scope = ScopeOf(course);
        var allowed = permission is not null
            ? profile.Has(permission, scope, now)
            : profile.Has(Permissions.CourseManage, scope, now) || profile.Has(Permissions.CourseTeach, scope, now)
              || course.InstructorPersonId == user.PersonId;
        if (!allowed)
        {
            throw new ForbiddenException(permission ?? Permissions.CourseTeach);
        }

        return course;
    }

    private async Task RequireStaffAsync(Guid? personId, CancellationToken ct)
    {
        if (personId is { } p && !await db.UserAccounts.AnyAsync(a => a.PersonId == p, ct).ConfigureAwait(false))
        {
            throw new DomainException("validation", "The instructor must have a staff account.");
        }
    }

    private async Task<IReadOnlyList<CourseDto>> ToDtosAsync(IReadOnlyList<Course> courses, CancellationToken ct)
    {
        var ids = courses.Select(c => c.Id).ToList();
        var counts = await db.CourseEnrolments.AsNoTracking().Where(e => ids.Contains(e.CourseId) && e.Status == EnrolmentStatus.Active)
            .GroupBy(e => e.CourseId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct).ConfigureAwait(false);
        var branchIds = courses.Select(c => c.BranchId).Distinct().ToList();
        var branches = await db.Branches.AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, ct).ConfigureAwait(false);
        var instructorIds = courses.Where(c => c.InstructorPersonId != null).Select(c => c.InstructorPersonId!.Value).Distinct().ToList();
        var instructors = await db.People.AsNoTracking().Where(p => instructorIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.GivenName + " " + p.FamilyName, ct).ConfigureAwait(false);
        return courses.Select(c => new CourseDto(c.Id, c.Title, c.Description, c.Schedule, c.StartsOn, c.EndsOn, c.Capacity, counts.GetValueOrDefault(c.Id),
            c.Status.ToString(), c.BranchId, branches.GetValueOrDefault(c.BranchId) ?? string.Empty, c.SubOrganizationId, c.InstructorPersonId,
            c.InstructorPersonId is { } i ? instructors.GetValueOrDefault(i) : null)).ToList();
    }
}
