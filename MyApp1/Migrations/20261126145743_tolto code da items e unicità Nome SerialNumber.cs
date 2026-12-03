using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyApp1.Migrations
{
    /// <inheritdoc />
    public partial class toltocodedaitemseunicitàNomeSerialNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Code",
                table: "Item");

            migrationBuilder.AddColumn<int>(
                name: "ItemId",
                table: "SerialNumber",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_SerialNumber_ItemId",
                table: "SerialNumber",
                column: "ItemId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SerialNumber_Item_ItemId",
                table: "SerialNumber",
                column: "ItemId",
                principalTable: "Item",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SerialNumber_Item_ItemId",
                table: "SerialNumber");

            migrationBuilder.DropIndex(
                name: "IX_SerialNumber_ItemId",
                table: "SerialNumber");

            migrationBuilder.DropColumn(
                name: "ItemId",
                table: "SerialNumber");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Item",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SerialId",
                table: "Item",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Item_SerialId",
                table: "Item",
                column: "SerialId",
                unique: true,
                filter: "[SerialId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Item_SerialNumber_SerialId",
                table: "Item",
                column: "SerialId",
                principalTable: "SerialNumber",
                principalColumn: "Id");
        }
    }
}
