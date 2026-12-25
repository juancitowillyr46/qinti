using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Qinti.Api.Infrastructure.Database;

#nullable disable

namespace Qinti.Api.Migrations
{
    /// <inheritdoc />
    public partial class ConfirmOrder : Migration
    {
        private static readonly string[] TablesWithPolicies = ["orders", "order_items", "order_status_history", "order_counters", "payment_receipts", "menu_offer_options"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "media",
                table: "messages",
                type: "bytea",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "order_counters",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_date = table.Column<DateOnly>(type: "date", nullable: false),
                    last_number = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_counters", x => new { x.tenant_id, x.service_date });
                    table.CheckConstraint("ck_order_counters_last_number", "last_number > 0");
                    table.ForeignKey(
                        name: "fk_order_counters_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    service_date = table.Column<DateOnly>(type: "date", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    modality = table.Column<string>(type: "text", nullable: false),
                    customer_name = table.Column<string>(type: "text", nullable: false),
                    address = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    payment_method = table.Column<string>(type: "text", nullable: false),
                    subtotal = table.Column<int>(type: "integer", nullable: false),
                    delivery_fee = table.Column<int>(type: "integer", nullable: false),
                    total = table.Column<int>(type: "integer", nullable: false),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    courier_member_id = table.Column<Guid>(type: "uuid", nullable: true),
                    confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orders", x => x.id);
                    table.UniqueConstraint("ak_orders_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_orders_address", "address is not null or not (modality = 'DELIVERY')");
                    table.CheckConstraint("ck_orders_amounts", "subtotal >= 0 and delivery_fee >= 0 and total = subtotal + delivery_fee");
                    table.CheckConstraint("ck_orders_modality", "modality in ('DELIVERY', 'PICKUP')");
                    table.CheckConstraint("ck_orders_number", "number > 0");
                    table.CheckConstraint("ck_orders_payment_method", "payment_method in ('NEQUI', 'BANCOLOMBIA', 'CASH')");
                    table.CheckConstraint("ck_orders_status", "status in ('PENDING_PAYMENT', 'IN_PREPARATION', 'READY', 'OUT_FOR_DELIVERY', 'DELIVERED', 'CANCELLED', 'EXPIRED')");
                    table.ForeignKey(
                        name: "fk_orders_conversations_tenant_id_conversation_id",
                        columns: x => new { x.tenant_id, x.conversation_id },
                        principalTable: "conversations",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_customers_tenant_id_customer_id",
                        columns: x => new { x.tenant_id, x.customer_id },
                        principalTable: "customers",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_tenant_members_tenant_id_courier_member_id",
                        columns: x => new { x.tenant_id, x.courier_member_id },
                        principalTable: "tenant_members",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    option_id = table.Column<Guid>(type: "uuid", nullable: false),
                    offer_name = table.Column<string>(type: "text", nullable: false),
                    option_name = table.Column<string>(type: "text", nullable: false),
                    unit_price = table.Column<int>(type: "integer", nullable: false),
                    extra_price = table.Column<int>(type: "integer", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    line_total = table.Column<int>(type: "integer", nullable: false, computedColumnSql: "(unit_price + extra_price) * quantity", stored: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_items", x => x.id);
                    table.UniqueConstraint("ak_order_items_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_order_items_prices", "unit_price >= 0 and extra_price >= 0");
                    table.CheckConstraint("ck_order_items_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_order_items_menu_offer_options_tenant_id_option_id",
                        columns: x => new { x.tenant_id, x.option_id },
                        principalTable: "menu_offer_options",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_items_orders_tenant_id_order_id",
                        columns: x => new { x.tenant_id, x.order_id },
                        principalTable: "orders",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_items_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    source = table.Column<string>(type: "text", nullable: false),
                    member_id = table.Column<Guid>(type: "uuid", nullable: true),
                    message_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_status_history", x => x.id);
                    table.UniqueConstraint("ak_order_status_history_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_order_status_history_source", "source in ('AGENT', 'MEMBER', 'SYSTEM')");
                    table.CheckConstraint("ck_order_status_history_status", "status in ('PENDING_PAYMENT', 'IN_PREPARATION', 'READY', 'OUT_FOR_DELIVERY', 'DELIVERED', 'CANCELLED', 'EXPIRED')");
                    table.ForeignKey(
                        name: "fk_order_status_history_messages_tenant_id_message_id",
                        columns: x => new { x.tenant_id, x.message_id },
                        principalTable: "messages",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_status_history_orders_tenant_id_order_id",
                        columns: x => new { x.tenant_id, x.order_id },
                        principalTable: "orders",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_status_history_tenant_members_tenant_id_member_id",
                        columns: x => new { x.tenant_id, x.member_id },
                        principalTable: "tenant_members",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_status_history_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_receipts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false),
                    mime_type = table.Column<string>(type: "text", nullable: false),
                    size_bytes = table.Column<int>(type: "integer", nullable: false, computedColumnSql: "octet_length(content)", stored: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_receipts", x => x.id);
                    table.UniqueConstraint("ak_payment_receipts_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_payment_receipts_mime_type", "mime_type in ('image/jpeg', 'image/png')");
                    table.CheckConstraint("ck_payment_receipts_size_bytes", "size_bytes between 1 and 5242880");
                    table.ForeignKey(
                        name: "fk_payment_receipts_messages_tenant_id_message_id",
                        columns: x => new { x.tenant_id, x.message_id },
                        principalTable: "messages",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_receipts_orders_tenant_id_order_id",
                        columns: x => new { x.tenant_id, x.order_id },
                        principalTable: "orders",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_receipts_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_methods_bank_account_type",
                table: "payment_methods",
                sql: "account_type is not null or not (kind = 'BANCOLOMBIA')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_methods_transfer_account",
                table: "payment_methods",
                sql: "kind = 'CASH' or (account_number is not null and holder_name is not null)");

            migrationBuilder.CreateIndex(
                name: "ix_order_items_tenant_id_option_id",
                table: "order_items",
                columns: new[] { "tenant_id", "option_id" });

            migrationBuilder.CreateIndex(
                name: "ix_order_items_tenant_id_order_id",
                table: "order_items",
                columns: new[] { "tenant_id", "order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_order_status_history_tenant_id_member_id",
                table: "order_status_history",
                columns: new[] { "tenant_id", "member_id" });

            migrationBuilder.CreateIndex(
                name: "ix_order_status_history_tenant_id_message_id",
                table: "order_status_history",
                columns: new[] { "tenant_id", "message_id" });

            migrationBuilder.CreateIndex(
                name: "ix_order_status_history_tenant_id_order_id",
                table: "order_status_history",
                columns: new[] { "tenant_id", "order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_orders_tenant_id_conversation_id",
                table: "orders",
                columns: new[] { "tenant_id", "conversation_id" });

            migrationBuilder.CreateIndex(
                name: "ix_orders_tenant_id_courier_member_id",
                table: "orders",
                columns: new[] { "tenant_id", "courier_member_id" });

            migrationBuilder.CreateIndex(
                name: "ix_orders_tenant_id_customer_id",
                table: "orders",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_orders_tenant_id_service_date_number",
                table: "orders",
                columns: new[] { "tenant_id", "service_date", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_receipts_tenant_id_message_id",
                table: "payment_receipts",
                columns: new[] { "tenant_id", "message_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_receipts_tenant_id_order_id",
                table: "payment_receipts",
                columns: new[] { "tenant_id", "order_id" },
                unique: true);

            foreach (string table in TablesWithPolicies)
            {
                migrationBuilder.Sql(SqlScripts.Read($"policies/{table}.sql"));
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The policies of the new tables go with them; menu_offer_options goes back to read only, as in TakeOrder.
            migrationBuilder.Sql("drop policy if exists menu_offer_options_update on public.menu_offer_options");
            migrationBuilder.Sql("revoke update on table public.menu_offer_options from app_agent");

            migrationBuilder.DropTable(
                name: "order_counters");

            migrationBuilder.DropTable(
                name: "order_items");

            migrationBuilder.DropTable(
                name: "order_status_history");

            migrationBuilder.DropTable(
                name: "payment_receipts");

            migrationBuilder.DropTable(
                name: "orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_methods_bank_account_type",
                table: "payment_methods");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_methods_transfer_account",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "media",
                table: "messages");
        }
    }
}
