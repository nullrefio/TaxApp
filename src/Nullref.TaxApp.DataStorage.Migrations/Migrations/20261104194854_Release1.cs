using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.TaxApp.DataStorage.Migrations.Migrations;

[DbContext(typeof(DataMigrationContext))]
[Migration("20261104194854_Release1")]
public partial class Release1 : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_w2_filer_id",
            table: "w2");

        migrationBuilder.AddColumn<bool>(
            name: "is_retirement_plan",
            table: "w2",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<decimal>(
            name: "estimated_payments",
            table: "tax_return",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "long_term_capital_loss_carryover",
            table: "tax_return",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "short_term_capital_loss_carryover",
            table: "tax_return",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "spouse_year_of_death",
            table: "tax_return",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "student_loan_interest",
            table: "tax_return",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "can_be_claimed_as_dependent",
            table: "filer",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "education_claims_aotc",
            table: "filer",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<decimal>(
            name: "education_expenses",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "education_tax_free_assistance",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "educator_expenses",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "has_hsa",
            table: "filer",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "has_work_valid_ssn",
            table: "filer",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<decimal>(
            name: "hsa_distributions",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "hsa_family_limit_share",
            table: "filer",
            type: "numeric(18,4)",
            precision: 5,
            scale: 4,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "hsa_is_disabled",
            table: "filer",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "hsa_monthly_coverage",
            table: "filer",
            type: "character varying(12)",
            maxLength: 12,
            nullable: false,
            defaultValue: "",
            collation: "ci_collation");

        migrationBuilder.AddColumn<decimal>(
            name: "hsa_personal_contributions",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "hsa_qualified_expenses_paid",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "is_eligible_educator",
            table: "filer",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "is_full_time_student",
            table: "filer",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<decimal>(
            name: "retirement_distributions_testing_period",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "roth_ira_contribution",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "traditional_ira_contribution",
            table: "filer",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "could_be_claimed_by_other",
            table: "dependent",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<decimal>(
            name: "dependent_care_expenses",
            table: "dependent",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "education_claims_aotc",
            table: "dependent",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<decimal>(
            name: "education_expenses",
            table: "dependent",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "education_tax_free_assistance",
            table: "dependent",
            type: "numeric(18,4)",
            precision: 12,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "is_full_time_student",
            table: "dependent",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "is_permanently_disabled",
            table: "dependent",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "income_document",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tax_return_id = table.Column<Guid>(type: "uuid", nullable: false),
                filer_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                payer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                federal_tax_withheld = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                taxable_interest = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                tax_exempt_interest = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                early_withdrawal_penalty = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                ordinary_dividends = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                qualified_dividends = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                capital_gain_distributions = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                net_benefits = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                is_ira = table.Column<bool>(type: "boolean", nullable: false),
                gross_distribution = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                taxable_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                distribution_code = table.Column<int>(type: "integer", nullable: false),
                unemployment_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                proceeds = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                cost_basis = table.Column<decimal>(type: "numeric(18,4)", precision: 12, scale: 2, nullable: false),
                is_long_term = table.Column<bool>(type: "boolean", nullable: false),
                basis_reported_to_irs = table.Column<bool>(type: "boolean", nullable: false),
                has_adjustments = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_income_document", x => x.id);
                table.ForeignKey(
                    name: "fk_income_document_filer_filer_id",
                    column: x => x.filer_id,
                    principalTable: "filer",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_income_document_tax_return_tax_return_id",
                    column: x => x.tax_return_id,
                    principalTable: "tax_return",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_w2_filer_id",
            table: "w2",
            column: "filer_id");

        migrationBuilder.CreateIndex(
            name: "ix_income_document_filer_id",
            table: "income_document",
            column: "filer_id");

        migrationBuilder.CreateIndex(
            name: "ix_income_document_tax_return_id",
            table: "income_document",
            column: "tax_return_id");

        migrationBuilder.CreateIndex(
            name: "IX_IncomeDocument_Id",
            table: "income_document",
            column: "id");
    }
}
