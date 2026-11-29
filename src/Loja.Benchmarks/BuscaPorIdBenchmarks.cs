using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Dapper;
using Loja.Dados.Dapper;
using Loja.Dados.EF;
using Loja.Dominio;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Loja.Benchmarks;

// Regras de todos os benchmarks (ver o doc de análise):
// - o contexto do EF e a conexão do Dapper são criados DENTRO de cada medição;
// - as opções do EF são montadas uma vez só (Ambiente.Fabrica), como num app real;
// - cada par comparado seleciona as mesmas colunas;
// - cada categoria tem a sua linha de base, então a coluna Ratio compara o par certo.

/// <summary>Ler um registro pela chave. H1: cliente completo. H4: três colunas.</summary>
[MemoryDiagnoser]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class BuscaPorIdBenchmarks
{
    // Mesmos nomes de categoria da ListagemBenchmarks, para o gráfico do slide 10.
    private const string Completo = "cliente completo";
    private const string Resumo = "tres colunas";

    // Campo, e não constante: com uma constante, o EF escreveria o valor direto no SQL
    // em vez de usar um parâmetro, e a comparação com o Dapper (@id) ficaria desigual.
    private readonly int _id = GeradorDeDados.IdDeExemplo;

    [Benchmark(Baseline = true), BenchmarkCategory(Completo)]
    public Cliente? Dapper()
    {
        using var conn = new SqliteConnection(Ambiente.ConnString);
        return conn.QueryFirstOrDefault<Cliente>(SqlDapper.ClientePorId, new { id = _id });
    }

    // "EF padrão": rastreamento ligado e FirstOrDefault (Find olharia antes o que o contexto já tem).
    [Benchmark, BenchmarkCategory(Completo)]
    public Cliente? EfPadrao()
    {
        using var db = Ambiente.Fabrica.CreateDbContext();
        return db.Clientes.FirstOrDefault(c => c.Id == _id);
    }

    [Benchmark, BenchmarkCategory(Completo)]
    public Cliente? EfSemRastreamento()
    {
        using var db = Ambiente.Fabrica.CreateDbContext();
        return db.Clientes.AsNoTracking().FirstOrDefault(c => c.Id == _id);
    }

    [Benchmark(Baseline = true), BenchmarkCategory(Resumo)]
    public ClienteResumo? DapperResumo()
    {
        using var conn = new SqliteConnection(Ambiente.ConnString);
        return conn.QueryFirstOrDefault<ClienteResumo>(SqlDapper.ResumoPorId, new { id = _id });
    }

    // Mesmo SQL de SqlDapper.ResumoPorId. A string interpolada vira parâmetro (forma segura);
    // VariantesDoBenchmarkTests garante que os dois devolvem o mesmo resultado.
    [Benchmark, BenchmarkCategory(Resumo)]
    public ClienteResumo? EfSqlQuery()
    {
        using var db = Ambiente.Fabrica.CreateDbContext();
        return db.Database
            .SqlQuery<ClienteResumo>($"SELECT Id, Nome, Cidade FROM Clientes WHERE Id = {_id}")
            .AsEnumerable()
            .FirstOrDefault();
    }
}
