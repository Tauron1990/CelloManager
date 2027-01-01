using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CelloManager.Data.Migrations;

/// <inheritdoc />
#pragma warning disable MA0048
#pragma warning disable S101
public partial class _20270101223804_AddJobFinishing : Migration
#pragma warning restore S101
#pragma warning restore MA0048
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Finishing",
            table: "JobParts",
            type: "TEXT",
            nullable: false,
            defaultValue: "[]");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Finishing",
            table: "JobParts");
    }
}
