using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CelloManager.Data.Migrations;

/// <inheritdoc />
#pragma warning disable MA0048
#pragma warning disable S101
public partial class _20270101205653_AddJobs : Migration
#pragma warning restore S101
#pragma warning restore MA0048
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Jobs",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                Version = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                Customer = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                DueDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Urgency = table.Column<int>(type: "INTEGER", nullable: false),
                Completed = table.Column<long>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Jobs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "JobParts",
            columns: table => new
            {
                JobId = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                Id = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                Position = table.Column<int>(type: "INTEGER", nullable: false),
                Label = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                SpoolId = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Category = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Sides = table.Column<int>(type: "INTEGER", nullable: false),
                Width = table.Column<decimal>(type: "TEXT", nullable: false),
                Length = table.Column<decimal>(type: "TEXT", nullable: false),
                Sheets = table.Column<int>(type: "INTEGER", nullable: false),
                Completed = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobParts", x => new { x.JobId, x.Id });
                table.ForeignKey(
                    name: "FK_JobParts_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_JobParts_SpoolId",
            table: "JobParts",
            column: "SpoolId");

        migrationBuilder.CreateIndex(
            name: "IX_Jobs_Completed",
            table: "Jobs",
            column: "Completed");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "JobParts");

        migrationBuilder.DropTable(
            name: "Jobs");
    }
}
