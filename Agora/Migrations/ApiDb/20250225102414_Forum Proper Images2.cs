using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Migrations.ApiDb
{
    /// <inheritdoc />
    public partial class ForumProperImages2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Forums_Images_BannerId",
                table: "Forums");

            migrationBuilder.DropForeignKey(
                name: "FK_Forums_Images_MiniatureId",
                table: "Forums");

            migrationBuilder.DropIndex(
                name: "IX_Forums_BannerId",
                table: "Forums");

            migrationBuilder.DropIndex(
                name: "IX_Forums_MiniatureId",
                table: "Forums");

            migrationBuilder.DropColumn(
                name: "BannerId",
                table: "Forums");

            migrationBuilder.DropColumn(
                name: "MiniatureId",
                table: "Forums");

            migrationBuilder.AddColumn<string>(
                name: "BannerUrl",
                table: "Forums",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MiniatureUrl",
                table: "Forums",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BannerUrl",
                table: "Forums");

            migrationBuilder.DropColumn(
                name: "MiniatureUrl",
                table: "Forums");

            migrationBuilder.AddColumn<Guid>(
                name: "BannerId",
                table: "Forums",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MiniatureId",
                table: "Forums",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Forums_BannerId",
                table: "Forums",
                column: "BannerId");

            migrationBuilder.CreateIndex(
                name: "IX_Forums_MiniatureId",
                table: "Forums",
                column: "MiniatureId");

            migrationBuilder.AddForeignKey(
                name: "FK_Forums_Images_BannerId",
                table: "Forums",
                column: "BannerId",
                principalTable: "Images",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_Forums_Images_MiniatureId",
                table: "Forums",
                column: "MiniatureId",
                principalTable: "Images",
                principalColumn: "id");
        }
    }
}
