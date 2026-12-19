using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WinAdmin.Infrastructure.Storage;

#nullable disable

namespace WinAdmin.Infrastructure.Storage.Migrations
{
    [DbContext(typeof(WinAdminDbContext))]
    [Migration("20260723160000_AddUserMfaAndLockout")]
    public partial class AddUserMfaAndLockout : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "TotpSecret", table: "Users", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<bool>(name: "TotpEnabled", table: "Users", type: "INTEGER", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<int>(name: "FailedLoginCount", table: "Users", type: "INTEGER", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<long>(name: "LockoutEnd", table: "Users", type: "INTEGER", nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "TotpSecret", table: "Users");
            migrationBuilder.DropColumn(name: "TotpEnabled", table: "Users");
            migrationBuilder.DropColumn(name: "FailedLoginCount", table: "Users");
            migrationBuilder.DropColumn(name: "LockoutEnd", table: "Users");
        }
    }
}
