using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.TaxApp.DataStorage.Migrations.Migrations;

[DbContext(typeof(DataMigrationContext))]
[Migration("20261105064357_BrowserSession")]
public partial class BrowserSession : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "browser_session",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                token_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                last_seen_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                answers = table.Column<string>(type: "jsonb", nullable: false),
                user_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                claimed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_browser_session", x => x.id);
                table.ForeignKey(
                    name: "fk_browser_session_user_account_user_account_id",
                    column: x => x.user_account_id,
                    principalTable: "user_account",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "browser_session_w2",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                browser_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                parsed = table.Column<string>(type: "jsonb", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_browser_session_w2", x => x.id);
                table.ForeignKey(
                    name: "fk_browser_session_w2_browser_session_browser_session_id",
                    column: x => x.browser_session_id,
                    principalTable: "browser_session",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_browser_session_expires_timestamp",
            table: "browser_session",
            column: "expires_timestamp");

        migrationBuilder.CreateIndex(
            name: "ix_browser_session_token_hash",
            table: "browser_session",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_browser_session_user_account_id",
            table: "browser_session",
            column: "user_account_id");

        migrationBuilder.CreateIndex(
            name: "IX_BrowserSession_Id",
            table: "browser_session",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_browser_session_w2_browser_session_id",
            table: "browser_session_w2",
            column: "browser_session_id");

        migrationBuilder.CreateIndex(
            name: "IX_BrowserSessionW2_Id",
            table: "browser_session_w2",
            column: "id");
    }

        protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "browser_session_w2");

        migrationBuilder.DropTable(
            name: "browser_session");
    }
}
