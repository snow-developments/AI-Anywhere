using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Anywhere.Models.Migrations {
  /// <inheritdoc />
  public partial class AddProfileModels : Migration {
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder) {
      migrationBuilder.AddColumn<string>(
          name: "Models",
          table: "Profiles",
          type: "TEXT",
          nullable: false,
          defaultValue: "[]");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) {
      migrationBuilder.DropColumn(
          name: "Models",
          table: "Profiles");
    }
  }
}
