using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ComMP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EventsCourses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "course",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sub_organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    schedule = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    starts_on = table.Column<DateOnly>(type: "date", nullable: false),
                    ends_on = table.Column<DateOnly>(type: "date", nullable: true),
                    capacity = table.Column<int>(type: "integer", nullable: true),
                    instructor_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_course", x => x.id);
                    table.ForeignKey(
                        name: "fk_course_branch_branch_id",
                        column: x => x.branch_id,
                        principalSchema: "commp",
                        principalTable: "branch",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_course_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_course_person_instructor_person_id",
                        column: x => x.instructor_person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_course_sub_organization_sub_organization_id",
                        column: x => x.sub_organization_id,
                        principalSchema: "commp",
                        principalTable: "sub_organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "course_enrolment",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    course_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    enrolled_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    enrolled_by_person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status_changed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_course_enrolment", x => x.id);
                    table.ForeignKey(
                        name: "fk_course_enrolment_course_course_id",
                        column: x => x.course_id,
                        principalSchema: "commp",
                        principalTable: "course",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_course_enrolment_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "event",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sub_organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    course_id = table.Column<Guid>(type: "uuid", nullable: true),
                    type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    starts_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ends_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    visibility = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    registration_mode = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    capacity = table.Column<int>(type: "integer", nullable: true),
                    confirmed_count = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_by_person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_event", x => x.id);
                    table.ForeignKey(
                        name: "fk_event_branch_branch_id",
                        column: x => x.branch_id,
                        principalSchema: "commp",
                        principalTable: "branch",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_event_course_course_id",
                        column: x => x.course_id,
                        principalSchema: "commp",
                        principalTable: "course",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_event_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_event_sub_organization_sub_organization_id",
                        column: x => x.sub_organization_id,
                        principalSchema: "commp",
                        principalTable: "sub_organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "event_registration",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    invited_by_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_by_person_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_event_registration", x => x.id);
                    table.ForeignKey(
                        name: "fk_event_registration_event_event_id",
                        column: x => x.event_id,
                        principalSchema: "commp",
                        principalTable: "event",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_event_registration_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_course_branch_id",
                schema: "commp",
                table: "course",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_course_instructor_person_id",
                schema: "commp",
                table: "course",
                column: "instructor_person_id");

            migrationBuilder.CreateIndex(
                name: "ix_course_organization_id",
                schema: "commp",
                table: "course",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_course_sub_organization_id",
                schema: "commp",
                table: "course",
                column: "sub_organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_course_enrolment_course_id_person_id",
                schema: "commp",
                table: "course_enrolment",
                columns: new[] { "course_id", "person_id" });

            migrationBuilder.CreateIndex(
                name: "ix_course_enrolment_person_id",
                schema: "commp",
                table: "course_enrolment",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ix_event_branch_id",
                schema: "commp",
                table: "event",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_event_course_id",
                schema: "commp",
                table: "event",
                column: "course_id");

            migrationBuilder.CreateIndex(
                name: "ix_event_organization_id",
                schema: "commp",
                table: "event",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_event_status_starts_at_utc",
                schema: "commp",
                table: "event",
                columns: new[] { "status", "starts_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_event_sub_organization_id",
                schema: "commp",
                table: "event",
                column: "sub_organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_event_registration_event_id_person_id",
                schema: "commp",
                table: "event_registration",
                columns: new[] { "event_id", "person_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_event_registration_person_id",
                schema: "commp",
                table: "event_registration",
                column: "person_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "course_enrolment",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "event_registration",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "event",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "course",
                schema: "commp");
        }
    }
}
