using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CelloManager.Data.Migrations;

/// <inheritdoc />
#pragma warning disable MA0048
#pragma warning disable S101
public partial class _20270101125132_AddFeedback : Migration
#pragma warning restore S101
#pragma warning restore MA0048
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Feedback",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                Text = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                Time = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                Context = table.Column<string>(type: "TEXT", nullable: false),
                State = table.Column<int>(type: "INTEGER", nullable: false),
                Answer = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                Closed = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Feedback", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Feedback");
    }
}
