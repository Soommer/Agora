using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Migrations
{
    /// <inheritdoc />
    public partial class UseraddLiked : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LikedAgoras",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "LikedPosts",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LikedAgoras",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LikedPosts",
                table: "AspNetUsers");
        }
    }
}
