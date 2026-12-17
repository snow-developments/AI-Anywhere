using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Anywhere.Models.Migrations {
  /// <inheritdoc />
  public partial class AddSessionArchivedAt : Migration {
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder) {
      migrationBuilder.AddColumn<DateTime>(
          name: "ArchivedAt",
          table: "Sessions",
          type: "TEXT",
          nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) {
      migrationBuilder.DropColumn(
          name: "ArchivedAt",
          table: "Sessions");
    }
  }
}
