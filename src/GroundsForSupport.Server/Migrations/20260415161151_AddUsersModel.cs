using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroundsForSupport.Server.Migrations
{
  /// <inheritdoc />
  public partial class AddUsersModel : Migration
  {
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
      migrationBuilder.CreateTable(
          name: "Users",
          columns: table => new
          {
            Id = table.Column<int>(type: "INTEGER", nullable: false)
                  .Annotation("Sqlite:Autoincrement", true),
            GitHubId = table.Column<string>(type: "TEXT", nullable: false),
            GitHubUsername = table.Column<string>(type: "TEXT", nullable: false),
            Role = table.Column<string>(type: "TEXT", nullable: false),
            CreatedAtUnix = table.Column<long>(type: "INTEGER", nullable: false)
          },
          constraints: table =>
          {
            table.PrimaryKey("PK_Users", x => x.Id);
          });

      migrationBuilder.CreateIndex(
          name: "IX_Users_GitHubId",
          table: "Users",
          column: "GitHubId",
          unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
      migrationBuilder.DropTable(
          name: "Users");
    }
  }
}