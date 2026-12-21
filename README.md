# Expense Tracker API

[![CI](https://github.com/migueldecarlogomes/expense-tracker-api/actions/workflows/ci.yml/badge.svg)](https://github.com/migueldecarlogomes/expense-tracker-api/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927)

**Português** · [English](README.en.md)

API REST de controle de gastos pessoais, feita em **C# com ASP.NET Core e EF Core**. Você cadastra categorias, lança gastos e receitas, define um orçamento por categoria no mês e pede um relatório que mostra o saldo e o quanto do orçamento já foi usado.

📄 **Documentação da API:** [migueldecarlogomes.github.io/expense-tracker-api](https://migueldecarlogomes.github.io/expense-tracker-api/)
🐳 **Imagem Docker:** `ghcr.io/migueldecarlogomes/expense-tracker-api`

> A documentação no GitHub Pages mostra todos os endpoints e exemplos. Para fazer chamadas de verdade, rode a API na sua máquina com um comando (veja [Como rodar](#como-rodar)).

## O que a API faz

| Recurso | Endpoints | Regras |
|---|---|---|
| Categorias | `GET/POST /api/categories`, `GET/PUT/DELETE /api/categories/{id}` | Nome único. Não dá pra apagar categoria que tem lançamentos (409). |
| Lançamentos | `GET/POST /api/transactions`, `GET/PUT/DELETE /api/transactions/{id}` | Valor maior que zero. O tipo (gasto ou receita) vem da categoria. Filtro por período, categoria e tipo, com paginação. |
| Orçamentos | `GET /api/budgets?year=&month=`, `PUT /api/budgets`, `DELETE /api/budgets/{id}` | Só para categorias de gasto. Um por categoria por mês (o `PUT` cria ou atualiza). |
| Relatório do mês | `GET /api/reports/monthly?year=&month=` | Total de receitas, gastos e saldo. Por categoria: total, % do orçamento e status `Ok`, `Warning` (a partir de 80%) ou `Over` (passou do limite). |
| Resumo do ano | `GET /api/reports/yearly?year=&categoryId=` | Receitas, gastos e saldo de cada um dos 12 meses (consulta LINQ com `GroupBy`). A categoria é opcional. |
| Ranking | `GET /api/reports/ranking?from=&to=&type=&top=` | Categorias que mais gastaram (ou receberam) no período: posição, total, quantidade de lançamentos, média e % do total. Feito com **stored procedure chamada com Dapper**. |
| Saúde | `GET /health` | Confere se a API fala com o banco. |

Erros voltam no formato padrão **ProblemDetails** (RFC 9457): 400 para dado inválido ou regra quebrada, 404 para registro que não existe e 409 para conflito.

Exemplo de relatório:

```json
{
  "year": 2026, "month": 12,
  "totalIncome": 0, "totalExpenses": 512.40, "balance": -512.40,
  "categories": [
    { "categoryName": "Alimentação", "type": "Expense", "total": 512.40,
      "budgetLimit": 600.00, "percentUsed": 85.4, "budgetStatus": "Warning" }
  ]
}
```

## Arquitetura

```mermaid
flowchart LR
    C[Cliente HTTP] --> CT[Controllers<br/>validação dos DTOs]
    CT --> S[Services<br/>regras de negócio]
    S --> R[MonthlyReportBuilder<br/>cálculo puro]
    S --> DB[(AppDbContext<br/>EF Core + LINQ)]
    S --> DP[Dapper]
    DB --> SQL[(SQL Server)]
    DP --> SP[[usp_GetCategoryRanking]]
    SP --> SQL
```

| Pasta | Pra quê |
|---|---|
| `src/ExpenseTracker.Api/Controllers` | Recebem a requisição, validam o corpo (Data Annotations) e chamam o service. Não têm regra de negócio. |
| `src/ExpenseTracker.Api/Services` | As regras: categoria precisa existir, orçamento só para gasto, não apagar categoria com lançamentos etc. |
| `src/ExpenseTracker.Api/Domain` | Entidades (`Category`, `Transaction`, `Budget`) e a regra de status do orçamento. |
| `src/ExpenseTracker.Api/Data` | `DbContext`, mapeamento com Fluent API, migrations e os dados iniciais. |
| `src/ExpenseTracker.Api/Errors` | Exceções da aplicação e o `IExceptionHandler` que as transforma em ProblemDetails. |
| `tests/ExpenseTracker.Tests` | Testes de unidade e de integração. |

**Decisões que valem destacar:**
- **A soma por categoria roda no banco** (`GROUP BY` gerado pelo EF Core), e o cálculo do relatório fica numa classe sem banco (`MonthlyReportBuilder`), fácil de testar.
- **O tipo do lançamento vem da categoria.** Assim, um gasto nunca cai numa categoria de receita.
- **Valores em `decimal(18,2)`**, nunca `float`, porque é dinheiro.
- **Migrations aplicadas ao subir a API** (pode desligar em `Database:MigrateOnStartup`), com retry de conexão para quando o SQL Server ainda está iniciando.

## EF Core, LINQ e Dapper: quando cada um

| Onde | Ferramenta | Por quê |
|---|---|---|
| Cadastros (categorias, lançamentos, orçamentos) | **EF Core** | Tem validação de mudanças, migrations e consultas tipadas. Para criar, editar e apagar, é o mais simples e seguro. |
| Relatório do mês e resumo do ano | **LINQ com EF Core** | Agrupar e somar (`GroupBy` + `Sum`) com filtros fica claro em C#, e o EF Core traduz tudo para um `GROUP BY` que roda no SQL Server. Veja [`YearlySummaryService`](src/ExpenseTracker.Api/Services/YearlySummaryService.cs). |
| Ranking do período | **Stored procedure + Dapper** | O ranking usa recursos do SQL Server que ficam mais legíveis em SQL puro: CTE, `RANK() OVER` e `SUM() OVER ()` para o % do total. Na procedure o SQL fica num lugar só e pode ser ajustado no banco. O Dapper só chama a procedure e preenche o DTO, sem o rastreamento de mudanças do EF Core, que uma consulta só de leitura não precisa. |

A procedure [`dbo.usp_GetCategoryRanking`](src/ExpenseTracker.Api/Data/Migrations/20261221164639_AddCategoryRankingProcedure.cs) é criada por uma **migration do EF Core**. Assim, ela vai junto com o resto do banco, sem script manual. O Dapper usa a mesma conexão do `DbContext`, então só existe uma connection string. Veja [`CategoryRankingService`](src/ExpenseTracker.Api/Services/CategoryRankingService.cs).

## Testes

São **42 testes com xUnit**:
- **Unidade:** regra de status do orçamento (limite de 80%, acima do limite, sem orçamento) e cálculo do relatório.
- **Integração:** sobem a API inteira em memória com `WebApplicationFactory` e usam um **SQL Server de verdade num container** (Testcontainers). O banco é limpo antes de cada teste com Respawn. Cobrem status HTTP, validação, filtros, paginação, regras e os relatórios de ponta a ponta, inclusive a stored procedure (criada pela migration no banco de teste) e a consulta LINQ do resumo anual.

```bash
dotnet test   # precisa do Docker aberto, por causa do SQL Server dos testes
```

## CI/CD

O [GitHub Actions](.github/workflows/ci.yml) roda a cada push e pull request:
1. **Build e testes** (inclusive os de integração com SQL Server em container).
2. Na `main`, **publica a imagem Docker** no GitHub Container Registry (`ghcr.io`).
3. Na `main`, **gera o arquivo OpenAPI** no build e publica a documentação no GitHub Pages.

## Como rodar

### Com Docker (mais fácil)

Precisa só do [Docker](https://www.docker.com/products/docker-desktop/).

```bash
git clone https://github.com/migueldecarlogomes/expense-tracker-api.git
cd expense-tracker-api
docker compose up --build
```

Abra **http://localhost:8080** para ver a documentação interativa (Scalar) e testar os endpoints. A API já sobe com algumas categorias cadastradas.

Para usar a imagem pronta do GitHub em vez de compilar: `docker compose pull api && docker compose up`.

> A senha do SQL Server no `compose.yaml` é só para rodar na sua máquina. Para trocar, defina a variável `SA_PASSWORD`. A imagem do SQL Server não roda em Mac com chip Apple (ARM).

### Sem Docker para a API

Precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download) e de um SQL Server (pode ser só o do compose: `docker compose up db`).

```bash
dotnet run --project src/ExpenseTracker.Api
```

A connection string fica em `src/ExpenseTracker.Api/appsettings.json` (`ConnectionStrings:Default`).

## Stack

C# 14 · .NET 10 · ASP.NET Core Web API · Entity Framework Core 10 · LINQ · Dapper · SQL Server 2022 (T-SQL, stored procedure) · xUnit v3 · WebApplicationFactory · Testcontainers · Respawn · Docker · Docker Compose · GitHub Actions · OpenAPI · Scalar

## Autor

Feito por [Miguel de Carlo Gomes](https://github.com/migueldecarlogomes), estudante de Análise e Desenvolvimento de Sistemas e estagiário de back-end .NET.

Licença [MIT](LICENSE).
