using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuctionHouse.Data.Migrations
{
    public partial class RestrictBidAuctionDelete : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_bids_auctions_auction_id",
                table: "bids");

            migrationBuilder.AddForeignKey(
                name: "FK_bids_auctions_auction_id",
                table: "bids",
                column: "auction_id",
                principalTable: "auctions",
                principalColumn: "auction_id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_bids_auctions_auction_id",
                table: "bids");

            migrationBuilder.AddForeignKey(
                name: "FK_bids_auctions_auction_id",
                table: "bids",
                column: "auction_id",
                principalTable: "auctions",
                principalColumn: "auction_id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
