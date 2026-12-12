using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ComMP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_product_instance",
                schema: "commp",
                table: "product_instance");

            migrationBuilder.AddPrimaryKey(
                name: "pk_product_instance",
                schema: "commp",
                table: "product_instance",
                column: "product_id");

            migrationBuilder.CreateTable(
                name: "audit_event",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actor_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                    active_branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    correlation_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_event", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "organization",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    time_zone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "otp_challenge",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contact_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    code_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    failed_attempts = table.Column<int>(type: "integer", nullable: false),
                    consumed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_otp_challenge", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "person",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    given_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    family_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    preferred_language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_person", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "branch",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    city = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_branch", x => x.id);
                    table.ForeignKey(
                        name: "fk_branch_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sub_organization",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sub_organization", x => x.id);
                    table.ForeignKey(
                        name: "fk_sub_organization_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "contact_point",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    value = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contact_point", x => x.id);
                    table.ForeignKey(
                        name: "fk_contact_point_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "scoped_role_assignment",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope_kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    scope_id = table.Column<Guid>(type: "uuid", nullable: false),
                    valid_from_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    valid_to_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    granted_by_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_by_person_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_scoped_role_assignment", x => x.id);
                    table.ForeignKey(
                        name: "fk_scoped_role_assignment_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_scoped_role_assignment_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_access",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    granted_by_person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    granted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_branch_access", x => x.id);
                    table.ForeignKey(
                        name: "fk_branch_access_branch_branch_id",
                        column: x => x.branch_id,
                        principalSchema: "commp",
                        principalTable: "branch",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_branch_access_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_account",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    login_contact = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_sign_in_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    active_branch_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_account", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_account_branch_active_branch_id",
                        column: x => x.active_branch_id,
                        principalSchema: "commp",
                        principalTable: "branch",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_user_account_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_membership",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sub_organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    state = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    default_branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ended_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization_membership", x => x.id);
                    table.ForeignKey(
                        name: "fk_organization_membership_branch_default_branch_id",
                        column: x => x.default_branch_id,
                        principalSchema: "commp",
                        principalTable: "branch",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_organization_membership_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_organization_membership_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_organization_membership_sub_organization_sub_organization_id",
                        column: x => x.sub_organization_id,
                        principalSchema: "commp",
                        principalTable: "sub_organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "refresh_token",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    client = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    replaced_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refresh_token", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_token_user_account_user_account_id",
                        column: x => x.user_account_id,
                        principalSchema: "commp",
                        principalTable: "user_account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_event_entity_type_entity_id",
                schema: "commp",
                table: "audit_event",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_event_occurred_at_utc",
                schema: "commp",
                table: "audit_event",
                column: "occurred_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_branch_organization_id_slug",
                schema: "commp",
                table: "branch",
                columns: new[] { "organization_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_branch_access_branch_id",
                schema: "commp",
                table: "branch_access",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_branch_access_person_id_branch_id",
                schema: "commp",
                table: "branch_access",
                columns: new[] { "person_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_contact_point_kind_value",
                schema: "commp",
                table: "contact_point",
                columns: new[] { "kind", "value" });

            migrationBuilder.CreateIndex(
                name: "ix_contact_point_person_id",
                schema: "commp",
                table: "contact_point",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ix_organization_slug",
                schema: "commp",
                table: "organization",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_organization_membership_default_branch_id",
                schema: "commp",
                table: "organization_membership",
                column: "default_branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_organization_membership_organization_id",
                schema: "commp",
                table: "organization_membership",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_organization_membership_person_id_organization_id_sub_organ~",
                schema: "commp",
                table: "organization_membership",
                columns: new[] { "person_id", "organization_id", "sub_organization_id", "type" });

            migrationBuilder.CreateIndex(
                name: "ix_organization_membership_sub_organization_id",
                schema: "commp",
                table: "organization_membership",
                column: "sub_organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenge_contact_hash_created_at_utc",
                schema: "commp",
                table: "otp_challenge",
                columns: new[] { "contact_hash", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_refresh_token_family_id",
                schema: "commp",
                table: "refresh_token",
                column: "family_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_token_token_hash",
                schema: "commp",
                table: "refresh_token",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_token_user_account_id",
                schema: "commp",
                table: "refresh_token",
                column: "user_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_scoped_role_assignment_organization_id",
                schema: "commp",
                table: "scoped_role_assignment",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_scoped_role_assignment_person_id",
                schema: "commp",
                table: "scoped_role_assignment",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ix_scoped_role_assignment_scope_kind_scope_id",
                schema: "commp",
                table: "scoped_role_assignment",
                columns: new[] { "scope_kind", "scope_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sub_organization_organization_id_slug",
                schema: "commp",
                table: "sub_organization",
                columns: new[] { "organization_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_account_active_branch_id",
                schema: "commp",
                table: "user_account",
                column: "active_branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_account_login_contact",
                schema: "commp",
                table: "user_account",
                column: "login_contact",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_account_person_id",
                schema: "commp",
                table: "user_account",
                column: "person_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_event",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "branch_access",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "contact_point",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "organization_membership",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "otp_challenge",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "refresh_token",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "scoped_role_assignment",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "sub_organization",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "user_account",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "branch",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "person",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "organization",
                schema: "commp");

            migrationBuilder.DropPrimaryKey(
                name: "pk_product_instance",
                schema: "commp",
                table: "product_instance");

            migrationBuilder.AddPrimaryKey(
                name: "PK_product_instance",
                schema: "commp",
                table: "product_instance",
                column: "product_id");
        }
    }
}
