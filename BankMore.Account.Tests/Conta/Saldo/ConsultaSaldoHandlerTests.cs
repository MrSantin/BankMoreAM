using BankMore.Account.Application.Conta.Saldo;
using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.Repositories;
using FluentAssertions;
using Moq;
using System.Net;

namespace BankMore.Account.Tests.Conta.Saldo;

public class ConsultaSaldoHandlerTests
{
    private readonly Mock<IContaCorrenteRepository> _contaRepositoryMock;
    private readonly Mock<IMovimentoRepository> _repositoryMock; // Representando o _repository do saldo
    private readonly ConsultaSaldoHandler _handler;

    public ConsultaSaldoHandlerTests()
    {
        _contaRepositoryMock = new Mock<IContaCorrenteRepository>();
        _repositoryMock = new Mock<IMovimentoRepository>();

        _handler = new ConsultaSaldoHandler(
            _contaRepositoryMock.Object,
            _repositoryMock.Object);
    }

    [Fact]
    public async Task Handle_DeveRetornarNotFound_QuandoContaNaoExistir()
    {
        // Arrange
        var query = new ConsultaSaldoQuery { IdConta = Guid.NewGuid() };

        _contaRepositoryMock.Setup(r => r.GetAsync(query.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ContaCorrente?)null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.NotFound);
        result.Message.Should().Be("A conta informada não foi encontrada");
    }

    [Fact]
    public async Task Handle_DeveRetornarNotFound_QuandoContaEstiverDesativada()
    {
        // Arrange
        var query = new ConsultaSaldoQuery { IdConta = Guid.NewGuid() };
        var contaInativa = new ContaCorrente { Ativo = false };

        _contaRepositoryMock.Setup(r => r.GetAsync(query.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contaInativa);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.NotFound);
        result.Message.Should().Be("A conta informada está desativada");
    }

    [Fact]
    public async Task Handle_DeveRetornarOkComSaldo_QuandoContaForAtivaEExistir()
    {
        // Arrange
        var query = new ConsultaSaldoQuery { IdConta = Guid.NewGuid() };
        var conta = new ContaCorrente
        {
            IdContaCorrente = query.IdConta,
            Ativo = true,
            Numero = 123456,
            Nome = "Cliente Teste"
        };
        decimal saldoEsperado = 1500.50m;

        _contaRepositoryMock.Setup(r => r.GetAsync(query.IdConta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conta);

        _repositoryMock.Setup(r => r.GetSaldoAsync(conta.IdContaCorrente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(saldoEsperado);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Status.Should().Be(HttpStatusCode.OK);
        result.Data.Should().BeOfType<ConsultaSaldoResponse>();

        var response = (ConsultaSaldoResponse)result.Data!;
        response.NumeroConta.Should().Be(conta.Numero);
        response.NomeTitular.Should().Be(conta.Nome);
        response.Saldo.Should().Be(saldoEsperado);
    }
}