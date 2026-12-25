using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qinti.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgentRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "order_id",
                table: "messages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "last_inbound_at",
                table: "conversations",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.CreateIndex(
                name: "ix_messages_tenant_id_order_id",
                table: "messages",
                columns: new[] { "tenant_id", "order_id" });

            migrationBuilder.AddForeignKey(
                name: "fk_messages_orders_tenant_id_order_id",
                table: "messages",
                columns: new[] { "tenant_id", "order_id" },
                principalTable: "orders",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_messages_orders_tenant_id_order_id",
                table: "messages");

            migrationBuilder.DropIndex(
                name: "ix_messages_tenant_id_order_id",
                table: "messages");

            migrationBuilder.DropColumn(
                name: "order_id",
                table: "messages");

            // The chats Qinti opened with a comanda have no message of that person yet.
            migrationBuilder.Sql("update conversations set last_inbound_at = created_at where last_inbound_at is null;");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "last_inbound_at",
                table: "conversations",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }
    }
}
