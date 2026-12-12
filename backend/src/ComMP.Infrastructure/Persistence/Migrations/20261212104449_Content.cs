using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ComMP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Content : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "media_asset",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    storage_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    width = table.Column<int>(type: "integer", nullable: false),
                    height = table.Column<int>(type: "integer", nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    alt_text = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    creator = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    licence = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    licence_detail = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    allowed_channels = table.Column<string[]>(type: "text[]", nullable: false),
                    review_on = table.Column<DateOnly>(type: "date", nullable: true),
                    evidence_reference = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    uploaded_by_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    uploaded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_media_asset", x => x.id);
                    table.ForeignKey(
                        name: "fk_media_asset_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_media_asset_person_uploaded_by_person_id",
                        column: x => x.uploaded_by_person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "content_item",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sub_organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    language = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    quote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    quote_author = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    source_credit = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    text_licence = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    cta_label = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    cta_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    event_id = table.Column<Guid>(type: "uuid", nullable: true),
                    image_asset_id = table.Column<Guid>(type: "uuid", nullable: true),
                    channels = table.Column<string[]>(type: "text[]", nullable: false),
                    publish_from_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    publish_until_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    published_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    published_by_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_content_item", x => x.id);
                    table.ForeignKey(
                        name: "fk_content_item_event_event_id",
                        column: x => x.event_id,
                        principalSchema: "commp",
                        principalTable: "event",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_content_item_media_asset_image_asset_id",
                        column: x => x.image_asset_id,
                        principalSchema: "commp",
                        principalTable: "media_asset",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_content_item_organization_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "commp",
                        principalTable: "organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_content_item_person_created_by_person_id",
                        column: x => x.created_by_person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_content_item_person_published_by_person_id",
                        column: x => x.published_by_person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_content_item_sub_organization_sub_organization_id",
                        column: x => x.sub_organization_id,
                        principalSchema: "commp",
                        principalTable: "sub_organization",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "channel_variant",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    content_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    caption = table.Column<string>(type: "character varying(2200)", maxLength: 2200, nullable: false),
                    hashtags = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    aspect = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    edited_by_hand = table.Column<bool>(type: "boolean", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_channel_variant", x => x.id);
                    table.ForeignKey(
                        name: "fk_channel_variant_content_item_content_item_id",
                        column: x => x.content_item_id,
                        principalSchema: "commp",
                        principalTable: "content_item",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "publication_record",
                schema: "commp",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    content_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    method = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    published_by_person_id = table.Column<Guid>(type: "uuid", nullable: true),
                    published_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    external_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_publication_record", x => x.id);
                    table.ForeignKey(
                        name: "fk_publication_record_content_item_content_item_id",
                        column: x => x.content_item_id,
                        principalSchema: "commp",
                        principalTable: "content_item",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_publication_record_person_published_by_person_id",
                        column: x => x.published_by_person_id,
                        principalSchema: "commp",
                        principalTable: "person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_channel_variant_content_item_id_channel",
                schema: "commp",
                table: "channel_variant",
                columns: new[] { "content_item_id", "channel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_content_item_created_by_person_id",
                schema: "commp",
                table: "content_item",
                column: "created_by_person_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_item_event_id",
                schema: "commp",
                table: "content_item",
                column: "event_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_item_image_asset_id",
                schema: "commp",
                table: "content_item",
                column: "image_asset_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_item_organization_id",
                schema: "commp",
                table: "content_item",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_item_published_by_person_id",
                schema: "commp",
                table: "content_item",
                column: "published_by_person_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_item_status_published_at_utc",
                schema: "commp",
                table: "content_item",
                columns: new[] { "status", "published_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_content_item_sub_organization_id",
                schema: "commp",
                table: "content_item",
                column: "sub_organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_media_asset_organization_id",
                schema: "commp",
                table: "media_asset",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_media_asset_storage_key",
                schema: "commp",
                table: "media_asset",
                column: "storage_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_media_asset_uploaded_by_person_id",
                schema: "commp",
                table: "media_asset",
                column: "uploaded_by_person_id");

            migrationBuilder.CreateIndex(
                name: "ix_publication_record_content_item_id_published_at_utc",
                schema: "commp",
                table: "publication_record",
                columns: new[] { "content_item_id", "published_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_publication_record_published_by_person_id",
                schema: "commp",
                table: "publication_record",
                column: "published_by_person_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "channel_variant",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "publication_record",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "content_item",
                schema: "commp");

            migrationBuilder.DropTable(
                name: "media_asset",
                schema: "commp");
        }
    }
}
