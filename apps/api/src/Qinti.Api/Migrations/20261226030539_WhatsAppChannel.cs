using Microsoft.EntityFrameworkCore.Migrations;
using Qinti.Api.Infrastructure.Database;

#nullable disable

namespace Qinti.Api.Migrations
{
    /// <inheritdoc />
    public partial class WhatsAppChannel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // resolve_channel also checks the WABA of a WhatsApp channel: the file drops the version without it.
            migrationBuilder.Sql(SqlScripts.Read("functions/resolve_channel.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("drop function if exists public.resolve_channel(text, text, text);");
        }
    }
}
