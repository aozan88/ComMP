using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ComMP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class People : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "development_stage",
                schema: "commp",
                table: "person",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "engagement",
                schema: "commp",
                table: "person",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "first_contact_on",
                schema: "commp",
                table: "person",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_follow_up_at_utc",
                schema: "commp",
                table: "person",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "next_follow_up_on",
                schema: "commp",
                table: "person",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "participation_tendency",
                schema: "commp",
                table: "person",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "registered_branch_id",
                schema: "commp",
                table: "person",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "responsible_person_id",
                schema: "commp",
                table: "person",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                schema: "commp",
                table: "person",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "consent_record",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purpose = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    given_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    recorded_by_person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    withdrawn_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consent_record", x => x.id);
                    table.ForeignKey(
                        name: "fk_consent_record_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "follow_up",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    recorded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    contacted_on = table.Column<DateOnly>(type: "date", nullable: false),
                    engagement = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    participation_tendency = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    development_stage = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    next_follow_up_on = table.Column<DateOnly>(type: "date", nullable: true),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    private_note = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    observations = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_follow_up", x => x.id);
                    table.ForeignKey(
                        name: "fk_follow_up_person_author_person_id",
                        column: x => x.author_person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_follow_up_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "privacy_notice_acknowledgement",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    notice_version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    acknowledged_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    recorded_by_person_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_privacy_notice_acknowledgement", x => x.id);
                    table.ForeignKey(
                        name: "fk_privacy_notice_acknowledgement_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_person_next_follow_up_on",
                schema: "commp",
                table: "person",
                column: "next_follow_up_on");

            migrationBuilder.CreateIndex(
                name: "ix_person_registered_branch_id",
                schema: "commp",
                table: "person",
                column: "registered_branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_person_responsible_person_id",
                schema: "commp",
                table: "person",
                column: "responsible_person_id");

            migrationBuilder.CreateIndex(
                name: "ix_consent_record_person_id_purpose",
                schema: "commp",
                table: "consent_record",
                columns: new[] { "person_id", "purpose" },
                unique: true,
                filter: "withdrawn_at_utc IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_follow_up_author_person_id",
                schema: "commp",
                table: "follow_up",
                column: "author_person_id");

            migrationBuilder.CreateIndex(
                name: "ix_follow_up_person_id_recorded_at_utc",
                schema: "commp",
                table: "follow_up",
                columns: new[] { "person_id", "recorded_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_privacy_notice_acknowledgement_person_id",
                schema: "commp",
                table: "privacy_notice_acknowledgement",
                column: "person_id");

            migrationBuilder.AddForeignKey(
                name: "fk_person_branch_registered_branch_id",
                schema: "commp",
                table: "person",
                column: "registered_branch_id",
                principalSchema: "commp",
                principalTable: "branch",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_person_person_responsible_person_id",
                schema: "commp",
                table: "person",
                column: "responsible_person_id",
                principalSchema: "commp",
                principalTable: "person",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_person_branch_registered_branch_id",
                schema: "commp",
                table: "person");

            migrationBuilder.DropForeignKey(
                name: "fk_person_person_responsible_person_id",
                schema: "commp",
                table: "person");

            migrationBuilder.DropTable(
                name: "consent_record",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "follow_up",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "privacy_notice_acknowledgement",
                schema: "commp");

            migrationBuilder.DropIndex(
                name: "ix_person_next_follow_up_on",
                schema: "commp",
                table: "person");

            migrationBuilder.DropIndex(
                name: "ix_person_registered_branch_id",
                schema: "commp",
                table: "person");

            migrationBuilder.DropIndex(
                name: "ix_person_responsible_person_id",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "development_stage",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "engagement",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "first_contact_on",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "last_follow_up_at_utc",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "next_follow_up_on",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "participation_tendency",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "registered_branch_id",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "responsible_person_id",
                schema: "commp",
                table: "person");

            migrationBuilder.DropColumn(
                name: "source",
                schema: "commp",
                table: "person");
        }
    }
}
