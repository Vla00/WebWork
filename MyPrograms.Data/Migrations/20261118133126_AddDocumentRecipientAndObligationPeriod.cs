using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyPrograms.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentRecipientAndObligationPeriod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "ClaimantId",
                table: "Documents",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<DateOnly>(
                name: "ObligationEndDate",
                table: "Documents",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ObligationStartDate",
                table: "Documents",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecipientPersonId",
                table: "Documents",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ClaimantId",
                table: "DocumentConditionHistory",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "RecipientPersonId",
                table: "DocumentConditionHistory",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_RecipientPersonId",
                table: "Documents",
                column: "RecipientPersonId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Documents_Recipient",
                table: "Documents",
                sql: "([ClaimantId] IS NOT NULL AND [RecipientPersonId] IS NULL) OR ([ClaimantId] IS NULL AND [RecipientPersonId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentConditionHistory_RecipientPersonId",
                table: "DocumentConditionHistory",
                column: "RecipientPersonId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DocumentConditionHistory_Recipient",
                table: "DocumentConditionHistory",
                sql: "([ClaimantId] IS NOT NULL AND [RecipientPersonId] IS NULL) OR ([ClaimantId] IS NULL AND [RecipientPersonId] IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentConditionHistory_Person_RecipientPersonId",
                table: "DocumentConditionHistory",
                column: "RecipientPersonId",
                principalTable: "Person",
                principalColumn: "PersonId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_RecipientPerson",
                table: "Documents",
                column: "RecipientPersonId",
                principalTable: "Person",
                principalColumn: "PersonId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentConditionHistory_Person_RecipientPersonId",
                table: "DocumentConditionHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_RecipientPerson",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_RecipientPersonId",
                table: "Documents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Documents_Recipient",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_DocumentConditionHistory_RecipientPersonId",
                table: "DocumentConditionHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DocumentConditionHistory_Recipient",
                table: "DocumentConditionHistory");

            migrationBuilder.DropColumn(
                name: "ObligationEndDate",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "ObligationStartDate",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "RecipientPersonId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "RecipientPersonId",
                table: "DocumentConditionHistory");

            migrationBuilder.AlterColumn<int>(
                name: "ClaimantId",
                table: "Documents",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ClaimantId",
                table: "DocumentConditionHistory",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
