using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BankMore.Account.Infrastructure.Migrations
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
                name: "usuario",
                columns: table => new
                {
                    idusuario = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    nome = table.Column<string>(type: "NVARCHAR2(150)", maxLength: 150, nullable: false),
                    cpf = table.Column<string>(type: "VARCHAR2(11)", unicode: false, maxLength: 11, nullable: false),
                    senha = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    salt = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    UltimoLogin = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario", x => x.idusuario);
                });

            migrationBuilder.CreateTable(
                name: "contacorrente",
                columns: table => new
                {
                    idcontacorrente = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    numero = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    nome = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    ativo = table.Column<bool>(type: "BOOLEAN", nullable: false, defaultValue: true),
                    senha = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    salt = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    idusuario = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contacorrente", x => x.idcontacorrente);
                    table.ForeignKey(
                        name: "FK_contacorrente_usuario_idusuario",
                        column: x => x.idusuario,
                        principalTable: "usuario",
                        principalColumn: "idusuario",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "movimento",
                columns: table => new
                {
                    idmovimento = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    idcontacorrente = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    datamovimento = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    tipomovimento = table.Column<string>(type: "VARCHAR2(1)", unicode: false, maxLength: 1, nullable: false),
                    valor = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movimento", x => x.idmovimento);
                    table.ForeignKey(
                        name: "FK_movimento_contacorrente_idcontacorrente",
                        column: x => x.idcontacorrente,
                        principalTable: "contacorrente",
                        principalColumn: "idcontacorrente",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_contacorrente_idusuario",
                table: "contacorrente",
                column: "idusuario",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contacorrente_numero",
                table: "contacorrente",
                column: "numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_movimento_idcontacorrente_datamovimento",
                table: "movimento",
                columns: new[] { "idcontacorrente", "datamovimento" });

            migrationBuilder.CreateIndex(
                name: "IX_usuario_cpf",
                table: "usuario",
                column: "cpf",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "idempotencia");

            migrationBuilder.DropTable(
                name: "movimento");

            migrationBuilder.DropTable(
                name: "contacorrente");

            migrationBuilder.DropTable(
                name: "usuario");
        }
    }
}
