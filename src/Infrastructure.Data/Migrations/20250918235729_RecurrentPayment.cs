using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Organization.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecurrentPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Frequency",
                table: "Payments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Installment",
                table: "Payments",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Frequency",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Installment",
                table: "Payments");
        }
    }
}
