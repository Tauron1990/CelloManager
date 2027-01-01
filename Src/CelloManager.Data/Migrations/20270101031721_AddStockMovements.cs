using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CelloManager.Data.Migrations;

/// <inheritdoc />
#pragma warning disable MA0048
#pragma warning disable S101
public partial class _20270101031721_AddStockMovements : Migration
#pragma warning restore S101
#pragma warning restore MA0048
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StockMovements",
            columns: table => new
            {
                Number = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Time = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                SpoolId = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Category = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                Amount = table.Column<int>(type: "INTEGER", nullable: false),
                Stock = table.Column<int>(type: "INTEGER", nullable: false),
                Reverses = table.Column<long>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockMovements", x => x.Number);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_Reverses",
            table: "StockMovements",
            column: "Reverses",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_SpoolId",
            table: "StockMovements",
            column: "SpoolId");

        // Every existing foil starts its history with its current stock (kind 9 = InitialStock). Being part of the
        // migration, this happens exactly once and together with the creation of the table.
        migrationBuilder.Sql(
            """
            INSERT INTO "StockMovements" ("Time", "SpoolId", "Name", "Category", "Kind", "Amount", "Stock", "Reverses")
            SELECT strftime('%Y-%m-%d %H:%M:%f+00:00', 'now'), "Id", "Name", "Category", 9, "Amount", "Amount", NULL
            FROM "Spools"
            ORDER BY "Category", "Name", "Id";
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StockMovements");
    }
}
