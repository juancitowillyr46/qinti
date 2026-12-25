using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Qinti.Api.Infrastructure.Database;

#nullable disable

namespace Qinti.Api.Migrations
{
    /// <inheritdoc />
    public partial class TakeOrder : Migration
    {
        private static readonly string[] TablesWithPolicies = ["dishes", "daily_menus", "menu_offers", "menu_offer_options", "tool_calls", "model_calls"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "draft",
                table: "conversations",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "daily_menus",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    orders_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    source_image_path = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_daily_menus", x => x.id);
                    table.UniqueConstraint("ak_daily_menus_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_daily_menus_status", "status in ('DRAFT', 'PUBLISHED', 'CLOSED')");
                    table.ForeignKey(
                        name: "fk_daily_menus_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dishes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    aliases = table.Column<string[]>(type: "text[]", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dishes", x => x.id);
                    table.UniqueConstraint("ak_dishes_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_dishes_category", "category in ('SOUP', 'MAIN', 'SIDE', 'DRINK', 'DESSERT')");
                    table.ForeignKey(
                        name: "fk_dishes_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "model_calls",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    input_tokens = table.Column<int>(type: "integer", nullable: true),
                    output_tokens = table.Column<int>(type: "integer", nullable: true),
                    duration_ms = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_model_calls", x => x.id);
                    table.UniqueConstraint("ak_model_calls_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_model_calls_duration_ms", "duration_ms >= 0");
                    table.CheckConstraint("ck_model_calls_tokens", "input_tokens >= 0 and output_tokens >= 0");
                    table.ForeignKey(
                        name: "fk_model_calls_conversations_tenant_id_conversation_id",
                        columns: x => new { x.tenant_id, x.conversation_id },
                        principalTable: "conversations",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_model_calls_messages_tenant_id_message_id",
                        columns: x => new { x.tenant_id, x.message_id },
                        principalTable: "messages",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_model_calls_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tool_calls",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tool_name = table.Column<string>(type: "text", nullable: false),
                    arguments = table.Column<string>(type: "jsonb", nullable: false),
                    result = table.Column<string>(type: "jsonb", nullable: false),
                    is_error = table.Column<bool>(type: "boolean", nullable: false),
                    duration_ms = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tool_calls", x => x.id);
                    table.UniqueConstraint("ak_tool_calls_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_tool_calls_duration_ms", "duration_ms >= 0");
                    table.ForeignKey(
                        name: "fk_tool_calls_conversations_tenant_id_conversation_id",
                        columns: x => new { x.tenant_id, x.conversation_id },
                        principalTable: "conversations",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tool_calls_messages_tenant_id_message_id",
                        columns: x => new { x.tenant_id, x.message_id },
                        principalTable: "messages",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tool_calls_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "menu_offers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    daily_menu_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    price = table.Column<int>(type: "integer", nullable: false),
                    choice_label = table.Column<string>(type: "text", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_menu_offers", x => x.id);
                    table.UniqueConstraint("ak_menu_offers_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_menu_offers_price", "price >= 0");
                    table.ForeignKey(
                        name: "fk_menu_offers_daily_menus_tenant_id_daily_menu_id",
                        columns: x => new { x.tenant_id, x.daily_menu_id },
                        principalTable: "daily_menus",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_menu_offers_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "menu_offer_options",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    offer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dish_id = table.Column<Guid>(type: "uuid", nullable: false),
                    extra_price = table.Column<int>(type: "integer", nullable: false),
                    quota = table.Column<int>(type: "integer", nullable: true),
                    sold_count = table.Column<int>(type: "integer", nullable: false),
                    sold_out_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_menu_offer_options", x => x.id);
                    table.UniqueConstraint("ak_menu_offer_options_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_menu_offer_options_extra_price", "extra_price >= 0");
                    table.CheckConstraint("ck_menu_offer_options_quota", "quota >= 0");
                    table.CheckConstraint("ck_menu_offer_options_sold_count", "sold_count >= 0");
                    table.ForeignKey(
                        name: "fk_menu_offer_options_dishes_tenant_id_dish_id",
                        columns: x => new { x.tenant_id, x.dish_id },
                        principalTable: "dishes",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_menu_offer_options_menu_offers_tenant_id_offer_id",
                        columns: x => new { x.tenant_id, x.offer_id },
                        principalTable: "menu_offers",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_menu_offer_options_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_daily_menus_tenant_id_service_date",
                table: "daily_menus",
                columns: new[] { "tenant_id", "service_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_dishes_tenant_id_name",
                table: "dishes",
                columns: new[] { "tenant_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_menu_offer_options_tenant_id_dish_id",
                table: "menu_offer_options",
                columns: new[] { "tenant_id", "dish_id" });

            migrationBuilder.CreateIndex(
                name: "ix_menu_offer_options_tenant_id_offer_id_dish_id",
                table: "menu_offer_options",
                columns: new[] { "tenant_id", "offer_id", "dish_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_menu_offers_tenant_id_daily_menu_id",
                table: "menu_offers",
                columns: new[] { "tenant_id", "daily_menu_id" });

            migrationBuilder.CreateIndex(
                name: "ix_model_calls_tenant_id_conversation_id",
                table: "model_calls",
                columns: new[] { "tenant_id", "conversation_id" });

            migrationBuilder.CreateIndex(
                name: "ix_model_calls_tenant_id_message_id",
                table: "model_calls",
                columns: new[] { "tenant_id", "message_id" });

            migrationBuilder.CreateIndex(
                name: "ix_tool_calls_tenant_id_conversation_id",
                table: "tool_calls",
                columns: new[] { "tenant_id", "conversation_id" });

            migrationBuilder.CreateIndex(
                name: "ix_tool_calls_tenant_id_message_id",
                table: "tool_calls",
                columns: new[] { "tenant_id", "message_id" });

            foreach (string table in TablesWithPolicies)
            {
                migrationBuilder.Sql(SqlScripts.Read($"policies/{table}.sql"));
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "menu_offer_options");

            migrationBuilder.DropTable(
                name: "model_calls");

            migrationBuilder.DropTable(
                name: "tool_calls");

            migrationBuilder.DropTable(
                name: "dishes");

            migrationBuilder.DropTable(
                name: "menu_offers");

            migrationBuilder.DropTable(
                name: "daily_menus");

            migrationBuilder.DropColumn(
                name: "draft",
                table: "conversations");

            // The policies went with their tables.
        }
    }
}
