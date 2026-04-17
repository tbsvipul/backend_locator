using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NaviDeals.AdminAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddPhase3Fields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StartLocation",
                table: "Journeys",
                newName: "TagsJson");

            migrationBuilder.RenameColumn(
                name: "EndLocation",
                table: "Journeys",
                newName: "StartName");

            migrationBuilder.AddColumn<string>(
                name: "TagsJson",
                table: "Shops",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetRole",
                table: "Notifications",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<double>(
                name: "Distance",
                table: "Journeys",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<long>(
                name: "Duration",
                table: "Journeys",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<double>(
                name: "EndLat",
                table: "Journeys",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "EndLng",
                table: "Journeys",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EndName",
                table: "Journeys",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LikesCount",
                table: "Journeys",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ShopsJson",
                table: "Journeys",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "StartLat",
                table: "Journeys",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "StartLng",
                table: "Journeys",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Journeys",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Journeys",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ViewsCount",
                table: "Journeys",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Offers_KeeperId",
                table: "Offers",
                column: "KeeperId");

            migrationBuilder.AddForeignKey(
                name: "FK_Offers_Keepers_KeeperId",
                table: "Offers",
                column: "KeeperId",
                principalTable: "Keepers",
                principalColumn: "KeeperId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Offers_Keepers_KeeperId",
                table: "Offers");

            migrationBuilder.DropIndex(
                name: "IX_Offers_KeeperId",
                table: "Offers");

            migrationBuilder.DropColumn(
                name: "TagsJson",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "TargetRole",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "Distance",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "Duration",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "EndLat",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "EndLng",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "EndName",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "LikesCount",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "ShopsJson",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "StartLat",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "StartLng",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Journeys");

            migrationBuilder.DropColumn(
                name: "ViewsCount",
                table: "Journeys");

            migrationBuilder.RenameColumn(
                name: "TagsJson",
                table: "Journeys",
                newName: "StartLocation");

            migrationBuilder.RenameColumn(
                name: "StartName",
                table: "Journeys",
                newName: "EndLocation");

        }
    }
}
