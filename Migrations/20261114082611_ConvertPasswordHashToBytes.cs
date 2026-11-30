using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LaundryServiceAPI.Migrations
{
    /// <inheritdoc />
    public partial class ConvertPasswordHashToBytes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "PasswordHashBytes",
                table: "Users",
                type: "varbinary(512)",
                maxLength: 512,
                nullable: true);

            // Decode Identity's Base64 payload instead of casting the text to binary.
            // EXEC defers compilation until the new column exists in the migration batch.
            migrationBuilder.Sql("""
                SET QUOTED_IDENTIFIER ON;
                EXEC(N'UPDATE [Users]
                    SET [PasswordHashBytes] = CAST(N'''' AS xml).value(
                        ''xs:base64Binary(sql:column("PasswordHash"))'', ''varbinary(max)'');');
                """);

            migrationBuilder.AlterColumn<byte[]>(
                name: "PasswordHashBytes",
                table: "Users",
                type: "varbinary(512)",
                maxLength: 512,
                nullable: false,
                oldClrType: typeof(byte[]),
                oldType: "varbinary(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.DropColumn(name: "PasswordHash", table: "Users");
            migrationBuilder.RenameColumn(name: "PasswordHashBytes", table: "Users", newName: "PasswordHash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PasswordHashText",
                table: "Users",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.Sql("""
                SET QUOTED_IDENTIFIER ON;
                EXEC(N'UPDATE [Users]
                    SET [PasswordHashText] = CAST(N'''' AS xml).value(
                        ''xs:base64Binary(sql:column("PasswordHash"))'', ''nvarchar(max)'');');
                """);

            migrationBuilder.AlterColumn<string>(
                name: "PasswordHashText",
                table: "Users",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.DropColumn(name: "PasswordHash", table: "Users");
            migrationBuilder.RenameColumn(name: "PasswordHashText", table: "Users", newName: "PasswordHash");
        }
    }
}
