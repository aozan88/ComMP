using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ComMP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Finance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "financial_account",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    legal_recipient = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_financial_account", x => x.id);
                    table.ForeignKey(
                        name: "fk_financial_account_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "webhook_delivery",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    event_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    event_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    received_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    outcome = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    payload_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    payload = table.Column<string>(type: "text", nullable: true),
                    duplicate_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_webhook_delivery", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "financial_purpose",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sub_organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    category = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    financial_account_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_financial_purpose", x => x.id);
                    table.ForeignKey(
                        name: "fk_financial_purpose_financial_account_financial_account_id",
                        column: x => x.financial_account_id,
                        principalSchema: "commp",
                        principalTable: "financial_account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_financial_purpose_sub_organization_sub_organization_id",
                        column: x => x.sub_organization_id,
                        principalSchema: "commp",
                        principalTable: "sub_organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dues_plan",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    purpose_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    recurrence = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    course_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dues_plan", x => x.id);
                    table.ForeignKey(
                        name: "fk_dues_plan_course_course_id",
                        column: x => x.course_id,
                        principalSchema: "commp",
                        principalTable: "course",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_dues_plan_financial_purpose_purpose_id",
                        column: x => x.purpose_id,
                        principalSchema: "commp",
                        principalTable: "financial_purpose",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "obligation",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purpose_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dues_plan_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    due_on = table.Column<DateOnly>(type: "date", nullable: false),
                    paid_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    refunded_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    exempted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_obligation", x => x.id);
                    table.ForeignKey(
                        name: "fk_obligation_dues_plan_dues_plan_id",
                        column: x => x.dues_plan_id,
                        principalSchema: "commp",
                        principalTable: "dues_plan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_obligation_financial_purpose_purpose_id",
                        column: x => x.purpose_id,
                        principalSchema: "commp",
                        principalTable: "financial_purpose",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_obligation_person_person_id",
                        column: x => x.person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_attempt",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    obligation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failure_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_attempt", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_attempt_obligation_obligation_id",
                        column: x => x.obligation_id,
                        principalSchema: "commp",
                        principalTable: "obligation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_transaction",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    method = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    provider_transaction_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    attempt_id = table.Column<Guid>(type: "uuid", nullable: true),
                    recorded_by_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    external_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    refund_of_transaction_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_transaction", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_transaction_payment_attempt_attempt_id",
                        column: x => x.attempt_id,
                        principalSchema: "commp",
                        principalTable: "payment_attempt",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_allocation",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    transaction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    obligation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_allocation", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_allocation_obligation_obligation_id",
                        column: x => x.obligation_id,
                        principalSchema: "commp",
                        principalTable: "obligation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_allocation_payment_transaction_transaction_id",
                        column: x => x.transaction_id,
                        principalSchema: "commp",
                        principalTable: "payment_transaction",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_dues_plan_course_id",
                schema: "commp",
                table: "dues_plan",
                column: "course_id");

            migrationBuilder.CreateIndex(
                name: "ix_dues_plan_purpose_id",
                schema: "commp",
                table: "dues_plan",
                column: "purpose_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_account_organization_id",
                schema: "commp",
                table: "financial_account",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_purpose_financial_account_id",
                schema: "commp",
                table: "financial_purpose",
                column: "financial_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_purpose_organization_id_key",
                schema: "commp",
                table: "financial_purpose",
                columns: new[] { "organization_id", "key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_financial_purpose_sub_organization_id",
                schema: "commp",
                table: "financial_purpose",
                column: "sub_organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_obligation_dues_plan_id",
                schema: "commp",
                table: "obligation",
                column: "dues_plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_obligation_person_id_due_on",
                schema: "commp",
                table: "obligation",
                columns: new[] { "person_id", "due_on" });

            migrationBuilder.CreateIndex(
                name: "ix_obligation_purpose_id",
                schema: "commp",
                table: "obligation",
                column: "purpose_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocation_obligation_id",
                schema: "commp",
                table: "payment_allocation",
                column: "obligation_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocation_transaction_id",
                schema: "commp",
                table: "payment_allocation",
                column: "transaction_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_attempt_obligation_id",
                schema: "commp",
                table: "payment_attempt",
                column: "obligation_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_transaction_attempt_id",
                schema: "commp",
                table: "payment_transaction",
                column: "attempt_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_transaction_person_id",
                schema: "commp",
                table: "payment_transaction",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_transaction_provider_provider_transaction_id",
                schema: "commp",
                table: "payment_transaction",
                columns: new[] { "provider", "provider_transaction_id" },
                unique: true,
                filter: "provider_transaction_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_webhook_delivery_provider_event_id",
                schema: "commp",
                table: "webhook_delivery",
                columns: new[] { "provider", "event_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payment_allocation",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "webhook_delivery",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "payment_transaction",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "payment_attempt",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "obligation",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "dues_plan",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "financial_purpose",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "financial_account",
                schema: "commp");
        }
    }
}
