# BankMore

## Avisos importantes (boas práticas vs. conveniência para testes)

Este repositório contém algumas escolhas feitas **intencionalmente para facilitar a execução local e os testes**, mesmo sabendo que **não são as melhores práticas para ambientes produtivos**.

### 1) Arquivos `.env` no repositório

> **Importante:** Tenho ciência de que arquivos `.env` **não devem** ser versionados nem enviados para controle de código-fonte.

Neste projeto, eles foram incluídos **apenas para facilitar testes e reduzir atrito** para quem quiser subir o ambiente rapidamente (ex.: via Docker Compose).

Em um cenário real de produção, o recomendado é:
- usar **variáveis de ambiente no ambiente de execução** (CI/CD, container runtime, orquestrador),
- usar um **Secret Manager** (Azure Key Vault, AWS Secrets Manager, HashiCorp Vault, etc.),
- manter no repositório apenas exemplos do tipo:
  - `.env.example`
  - `.env.template`
  - documentação de variáveis necessárias

Ou seja: **em produção, versionar `.env` não é o correto**.

---

### 2) Migrações automáticas no `Program.cs`

Este projeto contém o trecho abaixo no `Program.cs`:

```csharp
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BankMoreApplicationContext>();
    await db.Database.MigrateAsync();
}
```

Apesar de funcionar bem para desenvolvimento e testes, **não é recomendado para produção**.

O ideal em ambientes produtivos é:
- ter uma **pipeline específica de migração** (CI/CD),
- executar migração como **etapa controlada** (antes do deploy, ou como job separado),
- registrar e auditar migrações (incluindo rollback/estratégia de falhas),
- evitar que a aplicação execute alterações estruturais automaticamente ao subir.

Esse trecho foi mantido aqui **para reduzir fricção em testes**, mas em produção o recomendado é **remover** e migrar via pipeline.

---

### 3) Uso do EF Core (ORM agnóstica)

Foi utilizado **Entity Framework Core** como ORM por ser uma abordagem **agnóstica ao banco de dados**, o que facilita:
- evolução do projeto com menor acoplamento,
- migrações e modelagem consistente,
- troca de provider com menor impacto,
- padronização de acesso a dados no ecossistema .NET.

Além disso, na versão atual do runtime (**.NET 10**), a performance do EF Core em cenários comuns **não costuma ficar tão inferior** à de micro-ORMs como o **Dapper**, especialmente quando:
- as consultas estão bem modeladas,
- há uso correto de tracking/no-tracking,
- índices e modelagem estão adequados,
- consultas evitam over-fetching.

Isso não elimina o valor do Dapper (principalmente em consultas ultra específicas e altamente otimizadas), mas o EF Core foi escolhido aqui por **equilíbrio entre produtividade, consistência, e desempenho suficiente** para o contexto.

---

## Conclusão

Em resumo:
- `.env` versionado **foi uma decisão consciente para facilitar testes**, não um padrão recomendado.
- `MigrateAsync()` no `Program.cs` **não é ideal em produção**; o correto é **pipeline de migração**.
- EF Core foi utilizado por ser **agnóstico ao banco** e, no **.NET 10**, tende a ter performance competitiva para a maioria dos cenários.
