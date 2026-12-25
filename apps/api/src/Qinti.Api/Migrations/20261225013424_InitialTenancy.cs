using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Qinti.Api.Infrastructure.Database;

#nullable disable

namespace Qinti.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialTenancy : Migration
    {
        private static readonly string[] TablesWithPolicies = ["tenants", "tenant_members", "member_roles", "channels", "payment_methods"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    timezone = table.Column<string>(type: "text", nullable: false),
                    greeting_text = table.Column<string>(type: "text", nullable: false),
                    delivery_fee = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenants", x => x.id);
                    table.CheckConstraint("ck_tenants_delivery_fee", "delivery_fee >= 0");
                    table.CheckConstraint("ck_tenants_status", "status in ('ACTIVE', 'SUSPENDED')");
                });

            migrationBuilder.CreateTable(
                name: "channels",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    external_id = table.Column<string>(type: "text", nullable: false),
                    waba_id = table.Column<string>(type: "text", nullable: true),
                    display_phone = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    access_token_ref = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_channels", x => x.id);
                    table.UniqueConstraint("ak_channels_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_channels_display_phone", "display_phone ~ '^\\+[1-9][0-9]{6,14}$'");
                    table.CheckConstraint("ck_channels_kind", "kind in ('WHATSAPP', 'SIMULATOR')");
                    table.CheckConstraint("ck_channels_simulator_external_id", "kind <> 'SIMULATOR' or external_id = id::text");
                    table.CheckConstraint("ck_channels_status", "status in ('ACTIVE', 'DISABLED')");
                    table.ForeignKey(
                        name: "fk_channels_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_methods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    account_number = table.Column<string>(type: "text", nullable: true),
                    account_type = table.Column<string>(type: "text", nullable: true),
                    holder_name = table.Column<string>(type: "text", nullable: true),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_methods", x => x.id);
                    table.UniqueConstraint("ak_payment_methods_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_payment_methods_account_type", "account_type in ('SAVINGS', 'CHECKING')");
                    table.CheckConstraint("ck_payment_methods_kind", "kind in ('NEQUI', 'BANCOLOMBIA', 'CASH')");
                    table.ForeignKey(
                        name: "fk_payment_methods_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_members",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    phone = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenant_members", x => x.id);
                    table.UniqueConstraint("ak_tenant_members_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_tenant_members_phone", "phone ~ '^\\+[1-9][0-9]{6,14}$'");
                    table.CheckConstraint("ck_tenant_members_status", "status in ('ACTIVE', 'DISABLED')");
                    table.ForeignKey(
                        name: "fk_tenant_members_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "member_roles",
                columns: table => new
                {
                    member_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_member_roles", x => new { x.member_id, x.role });
                    table.CheckConstraint("ck_member_roles_role", "role in ('OWNER', 'ADMIN', 'CASHIER', 'COURIER')");
                    table.ForeignKey(
                        name: "fk_member_roles_tenant_members_tenant_id_member_id",
                        columns: x => new { x.tenant_id, x.member_id },
                        principalTable: "tenant_members",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_member_roles_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_channels_external_id",
                table: "channels",
                column: "external_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_member_roles_tenant_id_member_id",
                table: "member_roles",
                columns: new[] { "tenant_id", "member_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_methods_tenant_id_kind",
                table: "payment_methods",
                columns: new[] { "tenant_id", "kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenant_members_tenant_id_phone",
                table: "tenant_members",
                columns: new[] { "tenant_id", "phone" },
                unique: true);

            // tenant_members.user_id points to Supabase Auth, outside EF's model: the portal's account, when it arrives.
            migrationBuilder.Sql("alter table public.tenant_members add constraint fk_tenant_members_user_id foreign key (user_id) references auth.users (id) on delete set null;");

            // Supabase gives anon and authenticated every privilege on new tables in public; Qinti does not use its Data API
            // (docs/security.md 4), and RLS does not stop TRUNCATE. EF's history also lives in public.
            migrationBuilder.Sql("""
                alter default privileges in schema public revoke all on tables from anon, authenticated;
                revoke all on all tables in schema public from anon, authenticated;
                alter table public."__EFMigrationsHistory" enable row level security;
                """);

            migrationBuilder.Sql(SqlScripts.Read("roles/app_agent.sql"));
            migrationBuilder.Sql(SqlScripts.Read("functions/current_tenant_id.sql"));
            migrationBuilder.Sql(SqlScripts.Read("functions/resolve_channel.sql"));
            foreach (string table in TablesWithPolicies)
            {
                migrationBuilder.Sql(SqlScripts.Read($"policies/{table}.sql"));
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "channels");

            migrationBuilder.DropTable(
                name: "member_roles");

            migrationBuilder.DropTable(
                name: "payment_methods");

            migrationBuilder.DropTable(
                name: "tenant_members");

            migrationBuilder.DropTable(
                name: "tenants");

            // The policies went with their tables. app_agent stays: roles belong to the whole server, not to this database.
            // The privileges of anon and authenticated are not given back: that would reopen the tables to the Data API.
            migrationBuilder.Sql("drop function if exists public.resolve_channel(text, text);");
            migrationBuilder.Sql("drop function if exists public.current_tenant_id();");
        }
    }
}
