using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GroundsForSupport.Server.Migrations
{
  /// <inheritdoc />
  public partial class AddUserIdToPayments : Migration
  {
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
      migrationBuilder.AddColumn<int>(
          name: "UserId",
          table: "Payments",
          type: "INTEGER",
          nullable: true);

      migrationBuilder.CreateIndex(
          name: "IX_Payments_UserId",
          table: "Payments",
          column: "UserId");

      migrationBuilder.AddForeignKey(
          name: "FK_Payments_Users_UserId",
          table: "Payments",
          column: "UserId",
          principalTable: "Users",
          principalColumn: "Id",
          onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
      migrationBuilder.DropForeignKey(
          name: "FK_Payments_Users_UserId",
          table: "Payments");

      migrationBuilder.DropIndex(
          name: "IX_Payments_UserId",
          table: "Payments");

      migrationBuilder.DropColumn(
          name: "UserId",
          table: "Payments");
    }
  }
}