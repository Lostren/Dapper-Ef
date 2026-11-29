using Microsoft.Data.Sqlite;

namespace Loja.Dados.EF;

/// <summary>
/// Onde fica o arquivo do banco. Mora no projeto do EF porque é o lado EF
/// que cria o arquivo e a estrutura (pelas migrations); o Dapper só recebe a connection string.
/// </summary>
public sealed record ConfiguracaoBanco(string Arquivo)
{
    /// <summary>
    /// Caminho fixo, usado por todos os projetos (inclusive pelo BenchmarkDotNet,
    /// que roda em outro processo e em outra pasta).
    /// </summary>
    public static ConfiguracaoBanco Padrao { get; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DapperVsEf",
        "loja.db"));

    // Calculada a cada leitura, para continuar certa se o record for copiado com "with".
    // Quem usa em laço (os benchmarks) guarda o valor uma vez.
    public string ConnString => new SqliteConnectionStringBuilder { DataSource = Arquivo }.ToString();

    public string Pasta => Path.GetDirectoryName(Path.GetFullPath(Arquivo)) ?? ".";
}
