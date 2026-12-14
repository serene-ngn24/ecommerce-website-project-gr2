using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IchigoPrinting.Data.Migrations;

public partial class AddQuoteDeliveryAddressSnapshots : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "RecipientNameSnapshot", table: "Quotes", type: "TEXT", maxLength: 200, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "PhoneNumberSnapshot", table: "Quotes", type: "TEXT", maxLength: 32, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "ProvinceOrCitySnapshot", table: "Quotes", type: "TEXT", maxLength: 200, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "WardSnapshot", table: "Quotes", type: "TEXT", maxLength: 200, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "AddressLineSnapshot", table: "Quotes", type: "TEXT", maxLength: 500, nullable: true);
        migrationBuilder.AddCheckConstraint(
            name: "CK_Quotes_DeliveryAddressSnapshot",
            table: "Quotes",
            sql: "(RecipientNameSnapshot IS NULL AND PhoneNumberSnapshot IS NULL AND ProvinceOrCitySnapshot IS NULL AND WardSnapshot IS NULL AND AddressLineSnapshot IS NULL) OR (RecipientNameSnapshot IS NOT NULL AND length(trim(RecipientNameSnapshot)) > 0 AND PhoneNumberSnapshot IS NOT NULL AND length(trim(PhoneNumberSnapshot)) > 0 AND ProvinceOrCitySnapshot IS NOT NULL AND length(trim(ProvinceOrCitySnapshot)) > 0 AND WardSnapshot IS NOT NULL AND AddressLineSnapshot IS NOT NULL AND length(trim(AddressLineSnapshot)) > 0)");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Quotes_DeliveryAddressSnapshot", table: "Quotes");
        migrationBuilder.DropColumn(name: "RecipientNameSnapshot", table: "Quotes");
        migrationBuilder.DropColumn(name: "PhoneNumberSnapshot", table: "Quotes");
        migrationBuilder.DropColumn(name: "ProvinceOrCitySnapshot", table: "Quotes");
        migrationBuilder.DropColumn(name: "WardSnapshot", table: "Quotes");
        migrationBuilder.DropColumn(name: "AddressLineSnapshot", table: "Quotes");
    }
}
