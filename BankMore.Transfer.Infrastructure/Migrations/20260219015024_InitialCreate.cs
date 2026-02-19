using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BankMore.Transfer.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "idempotencia",
                columns: table => new
                {
                    chave_idempotencia = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    requisicao = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: false),
                    resultado = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_idempotencia", x => x.chave_idempotencia);
                });

            migrationBuilder.CreateTable(
                name: "transferencia",
                columns: table => new
                {
                    idtransferencia = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    idcontacorrente_origem = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    idcontacorrente_destino = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    datamovimento = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    valor = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transferencia", x => x.idtransferencia);
                });

            migrationBuilder.CreateIndex(
                name: "IX_transferencia_idcontacorrente_destino_datamovimento",
                table: "transferencia",
                columns: new[] { "idcontacorrente_destino", "datamovimento" });

            migrationBuilder.CreateIndex(
                name: "IX_transferencia_idcontacorrente_origem_datamovimento",
                table: "transferencia",
                columns: new[] { "idcontacorrente_origem", "datamovimento" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "idempotencia");

            migrationBuilder.DropTable(
                name: "transferencia");
        }
    }
}
