using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyPrograms.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateChildPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChildPayments_Period",
                table: "ChildPayments");

            migrationBuilder.DropColumn(
                name: "PercentValue",
                table: "ChildPayments");

            migrationBuilder.DropColumn(
                name: "Period",
                table: "ChildPayments");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "TransferDate",
                table: "ChildPayments",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1),
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentOrderNumber",
                table: "ChildPayments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "UX_ChildPayments_Document_Order_Transfer",
                table: "ChildPayments",
                columns: new[] { "DocumentId", "PaymentOrderNumber", "TransferDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_ChildPayments_Document_Order_Transfer",
                table: "ChildPayments");

            migrationBuilder.DropColumn(
                name: "PaymentOrderNumber",
                table: "ChildPayments");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "TransferDate",
                table: "ChildPayments",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AddColumn<decimal>(
                name: "PercentValue",
                table: "ChildPayments",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateOnly>(
                name: "Period",
                table: "ChildPayments",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.CreateIndex(
                name: "IX_ChildPayments_Period",
                table: "ChildPayments",
                column: "Period");
        }
    }
}
