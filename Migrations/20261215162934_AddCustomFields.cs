using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genesis_Core_Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FieldDefinitions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    Archived = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AffiliateFieldValues",
                columns: table => new
                {
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    DefinitionId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Number = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    Boolean = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AffiliateFieldValues", x => new { x.OwnerId, x.DefinitionId });
                    table.ForeignKey(
                        name: "FK_AffiliateFieldValues_Affiliates_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Affiliates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AffiliateFieldValues_FieldDefinitions_DefinitionId",
                        column: x => x.DefinitionId,
                        principalTable: "FieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompanyFieldValues",
                columns: table => new
                {
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    DefinitionId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Number = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    Boolean = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyFieldValues", x => new { x.OwnerId, x.DefinitionId });
                    table.ForeignKey(
                        name: "FK_CompanyFieldValues_Companies_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompanyFieldValues_FieldDefinitions_DefinitionId",
                        column: x => x.DefinitionId,
                        principalTable: "FieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DependentFieldValues",
                columns: table => new
                {
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    DefinitionId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Number = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    Boolean = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DependentFieldValues", x => new { x.OwnerId, x.DefinitionId });
                    table.ForeignKey(
                        name: "FK_DependentFieldValues_Dependents_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Dependents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DependentFieldValues_FieldDefinitions_DefinitionId",
                        column: x => x.DefinitionId,
                        principalTable: "FieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentFieldValues",
                columns: table => new
                {
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    DefinitionId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Number = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    Boolean = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentFieldValues", x => new { x.OwnerId, x.DefinitionId });
                    table.ForeignKey(
                        name: "FK_PaymentFieldValues_AffiliatePayments_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AffiliatePayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PaymentFieldValues_FieldDefinitions_DefinitionId",
                        column: x => x.DefinitionId,
                        principalTable: "FieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServicePlanFieldValues",
                columns: table => new
                {
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    DefinitionId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Number = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    Boolean = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicePlanFieldValues", x => new { x.OwnerId, x.DefinitionId });
                    table.ForeignKey(
                        name: "FK_ServicePlanFieldValues_FieldDefinitions_DefinitionId",
                        column: x => x.DefinitionId,
                        principalTable: "FieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServicePlanFieldValues_ServicePlans_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "ServicePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AffiliateFieldValues_DefinitionId",
                table: "AffiliateFieldValues",
                column: "DefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyFieldValues_DefinitionId",
                table: "CompanyFieldValues",
                column: "DefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_DependentFieldValues_DefinitionId",
                table: "DependentFieldValues",
                column: "DefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentFieldValues_DefinitionId",
                table: "PaymentFieldValues",
                column: "DefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ServicePlanFieldValues_DefinitionId",
                table: "ServicePlanFieldValues",
                column: "DefinitionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AffiliateFieldValues");

            migrationBuilder.DropTable(
                name: "CompanyFieldValues");

            migrationBuilder.DropTable(
                name: "DependentFieldValues");

            migrationBuilder.DropTable(
                name: "PaymentFieldValues");

            migrationBuilder.DropTable(
                name: "ServicePlanFieldValues");

            migrationBuilder.DropTable(
                name: "FieldDefinitions");
        }
    }
}
