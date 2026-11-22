using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuctionHouse.Data.Migrations
{
    /// <inheritdoc />
    public partial class UserReferencesSetNull : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_auctions_users_seller_user_id",
                table: "auctions");

            migrationBuilder.DropForeignKey(
                name: "FK_bids_users_buyer_user_id",
                table: "bids");

            migrationBuilder.DropForeignKey(
                name: "FK_external_payments_users_user_id",
                table: "external_payments");

            migrationBuilder.AlterColumn<long>(
                name: "user_id",
                table: "external_payments",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "buyer_user_id",
                table: "bids",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "seller_user_id",
                table: "auctions",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddForeignKey(
                name: "FK_auctions_users_seller_user_id",
                table: "auctions",
                column: "seller_user_id",
                principalTable: "users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_bids_users_buyer_user_id",
                table: "bids",
                column: "buyer_user_id",
                principalTable: "users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_external_payments_users_user_id",
                table: "external_payments",
                column: "user_id",
                principalTable: "users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_auctions_users_seller_user_id",
                table: "auctions");

            migrationBuilder.DropForeignKey(
                name: "FK_bids_users_buyer_user_id",
                table: "bids");

            migrationBuilder.DropForeignKey(
                name: "FK_external_payments_users_user_id",
                table: "external_payments");

            migrationBuilder.AlterColumn<long>(
                name: "user_id",
                table: "external_payments",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "buyer_user_id",
                table: "bids",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "seller_user_id",
                table: "auctions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_auctions_users_seller_user_id",
                table: "auctions",
                column: "seller_user_id",
                principalTable: "users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_bids_users_buyer_user_id",
                table: "bids",
                column: "buyer_user_id",
                principalTable: "users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_external_payments_users_user_id",
                table: "external_payments",
                column: "user_id",
                principalTable: "users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
