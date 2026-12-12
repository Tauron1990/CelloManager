using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CelloManager.Data.Migrations;

/// <inheritdoc />
public partial class _20261210203554_AddOptions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Options",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                Value = table.Column<string>(type: "TEXT", nullable: false),
                VerifyData = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Options", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Options");
    }
}
