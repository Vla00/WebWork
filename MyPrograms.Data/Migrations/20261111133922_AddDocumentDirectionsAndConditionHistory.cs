using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MyPrograms.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentDirectionsAndConditionHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Справочник направлений.
            migrationBuilder.CreateTable(
                name: "DocumentDirection",
                columns: table => new
                {
                    DirectionId = table.Column<byte>(
                        type: "tinyint",
                        nullable: false),

                    Name = table.Column<string>(
                        type: "nvarchar(100)",
                        maxLength: 100,
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_DocumentDirection",
                        x => x.DirectionId);
                });

            migrationBuilder.InsertData(
                table: "DocumentDirection",
                columns: new[] { "DirectionId", "Name" },
                values: new object[,]
                {
            { (byte)1, "Обязанные" },
            { (byte)2, "Алименты" },
            { (byte)3, "Удержания" }
                });

            // История изменения условий удержания.
            migrationBuilder.CreateTable(
                name: "DocumentConditionHistory",
                columns: table => new
                {
                    HistoryId = table.Column<int>(
                        type: "int",
                        nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),

                    DocumentId = table.Column<int>(
                        type: "int",
                        nullable: false),

                    ClaimantId = table.Column<int>(
                        type: "int",
                        nullable: false),

                    PercentValue = table.Column<decimal>(
                        type: "decimal(5,2)",
                        nullable: false),

                    TotalDebtAmount = table.Column<decimal>(
                        type: "decimal(18,2)",
                        nullable: true),

                    StartDate = table.Column<DateOnly>(
                        type: "date",
                        nullable: false),

                    EndDate = table.Column<DateOnly>(
                        type: "date",
                        nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_DocumentConditionHistory",
                        x => x.HistoryId);

                    table.ForeignKey(
                        name: "FK_DocumentConditionHistory_Claimants_ClaimantId",
                        column: x => x.ClaimantId,
                        principalTable: "Claimants",
                        principalColumn: "ClaimantId");

                    table.ForeignKey(
                        name: "FK_DocumentConditionHistory_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "DocumentId");
                });

            // Направление добавляется к существующим документам.
            migrationBuilder.AddColumn<byte>(
                name: "DirectionId",
                table: "Documents",
                type: "tinyint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_DirectionId",
                table: "Documents",
                column: "DirectionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_DocumentDirection",
                table: "Documents",
                column: "DirectionId",
                principalTable: "DocumentDirection",
                principalColumn: "DirectionId");

            // Общая сумма долга хранится в карточке ChildDocument.
            migrationBuilder.AddColumn<decimal>(
                name: "TotalDebtAmount",
                table: "ChildDocuments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentConditionHistory_ClaimantId",
                table: "DocumentConditionHistory",
                column: "ClaimantId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentConditionHistory_DocumentId",
                table: "DocumentConditionHistory",
                column: "DocumentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                 name: "DocumentConditionHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_DocumentDirection",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_DirectionId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "DirectionId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "TotalDebtAmount",
                table: "ChildDocuments");

            migrationBuilder.DropTable(
                name: "DocumentDirection");
        }
    }
}
