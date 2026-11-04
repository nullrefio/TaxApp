using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.TaxApp.DataStorage.Migrations.Migrations;

[DbContext(typeof(DataMigrationContext))]
[Migration("20261104162333_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:CollationDefinition:ci_collation", "en-u-ks-primary,en-u-ks-primary,icu,False");

        migrationBuilder.CreateTable(
            name: "user_account",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false, collation: "ci_collation"),
                password_hash = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false, collation: "ci_collation"),
                is_email_verified = table.Column<bool>(type: "boolean", nullable: false),
                last_login_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_account", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "account_token",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                token_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                expires_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                used_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_account_token", x => x.id);
                table.ForeignKey(
                    name: "fk_account_token_user_account_user_account_id",
                    column: x => x.user_account_id,
                    principalTable: "user_account",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "tax_return",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                tax_year = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                filing_status = table.Column<int>(type: "integer", nullable: false),
                eligibility_answers = table.Column<string>(type: "jsonb", nullable: false),
                charitable_cash_gifts = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                address_line1 = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                address_line2 = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                state = table.Column<int>(type: "integer", nullable: false),
                postal_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, collation: "ci_collation"),
                routing_number_encrypted = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                account_number_encrypted = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_return", x => x.id);
                table.ForeignKey(
                    name: "fk_tax_return_user_account_user_account_id",
                    column: x => x.user_account_id,
                    principalTable: "user_account",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "dependent",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tax_return_id = table.Column<Guid>(type: "uuid", nullable: false),
                first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                date_of_birth = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                relationship = table.Column<int>(type: "integer", nullable: false),
                months_lived_with_filer = table.Column<int>(type: "integer", nullable: false),
                has_work_valid_ssn = table.Column<bool>(type: "boolean", nullable: false),
                ssn_encrypted = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                ssn_last4 = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_dependent", x => x.id);
                table.ForeignKey(
                    name: "fk_dependent_tax_return_tax_return_id",
                    column: x => x.tax_return_id,
                    principalTable: "tax_return",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "filer",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tax_return_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<int>(type: "integer", nullable: false),
                first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                date_of_birth = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                is_blind = table.Column<bool>(type: "boolean", nullable: false),
                ssn_encrypted = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                ssn_last4 = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true, collation: "ci_collation"),
                occupation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_filer", x => x.id);
                table.ForeignKey(
                    name: "fk_filer_tax_return_tax_return_id",
                    column: x => x.tax_return_id,
                    principalTable: "tax_return",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "return_calculation",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tax_return_id = table.Column<Guid>(type: "uuid", nullable: false),
                calculated_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                rules_version = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                input_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                lines = table.Column<string>(type: "jsonb", nullable: false),
                refund_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                amount_owed = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_return_calculation", x => x.id);
                table.ForeignKey(
                    name: "fk_return_calculation_tax_return_tax_return_id",
                    column: x => x.tax_return_id,
                    principalTable: "tax_return",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "w2",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tax_return_id = table.Column<Guid>(type: "uuid", nullable: false),
                filer_id = table.Column<Guid>(type: "uuid", nullable: false),
                employer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                employer_ein = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true, collation: "ci_collation"),
                box1wages = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                box2federal_tax_withheld = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                box3social_security_wages = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                box4social_security_tax_withheld = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                box5medicare_wages = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                box6medicare_tax_withheld = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                box7social_security_tips = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                box8allocated_tips = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                box10dependent_care_benefits = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                is_statutory_employee = table.Column<bool>(type: "boolean", nullable: false),
                box14b_occupation_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_w2", x => x.id);
                table.ForeignKey(
                    name: "fk_w2_filer_filer_id",
                    column: x => x.filer_id,
                    principalTable: "filer",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_w2_tax_return_tax_return_id",
                    column: x => x.tax_return_id,
                    principalTable: "tax_return",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "w2box12entry",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                w2id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<int>(type: "integer", nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_w2box12entry", x => x.id);
                table.ForeignKey(
                    name: "fk_w2box12entry_w2_w2id",
                    column: x => x.w2id,
                    principalTable: "w2",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_account_token_token_hash",
            table: "account_token",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_account_token_user_account_id",
            table: "account_token",
            column: "user_account_id");

        migrationBuilder.CreateIndex(
            name: "IX_AccountToken_Id",
            table: "account_token",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "IX_Dependent_Id",
            table: "dependent",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_dependent_tax_return_id",
            table: "dependent",
            column: "tax_return_id");

        migrationBuilder.CreateIndex(
            name: "IX_Filer_Id",
            table: "filer",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_filer_tax_return_id",
            table: "filer",
            column: "tax_return_id");

        migrationBuilder.CreateIndex(
            name: "ix_return_calculation_tax_return_id",
            table: "return_calculation",
            column: "tax_return_id");

        migrationBuilder.CreateIndex(
            name: "IX_ReturnCalculation_Id",
            table: "return_calculation",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_return_user_account_id",
            table: "tax_return",
            column: "user_account_id");

        migrationBuilder.CreateIndex(
            name: "ix_tax_return_user_account_id_tax_year",
            table: "tax_return",
            columns: new[] { "user_account_id", "tax_year" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TaxReturn_Id",
            table: "tax_return",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_user_account_email",
            table: "user_account",
            column: "email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserAccount_Id",
            table: "user_account",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_w2_filer_id",
            table: "w2",
            column: "filer_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_W2_Id",
            table: "w2",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_w2_tax_return_id",
            table: "w2",
            column: "tax_return_id");

        migrationBuilder.CreateIndex(
            name: "IX_W2Box12Entry_Id",
            table: "w2box12entry",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_w2box12entry_w2id",
            table: "w2box12entry",
            column: "w2id");
    }
}
