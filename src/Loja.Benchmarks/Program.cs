using BenchmarkDotNet.Running;
using Loja.Benchmarks;
using Loja.Dados.EF;
using Microsoft.Data.Sqlite;

// Modo à parte: tempo da primeira consulta num processo novo (hipótese H7).
if (args.Contains(PrimeiraConsulta.Argumento))
{
    PrimeiraConsulta.Executar(args, ConfiguracaoBanco.Padrao);
    return;
}

Console.WriteLine("Preparando o banco...");
InicializadorBanco.Preparar(ConfiguracaoBanco.Padrao);

// Fecha as conexões deste processo antes de medir. Ao fechar a última conexão, o SQLite
// leva para o arquivo principal o que estava no arquivo -wal.
SqliteConnection.ClearAllPools();

// Mostra um menu para escolher qual classe de benchmark rodar.
BenchmarkSwitcher.FromAssembly(typeof(Ambiente).Assembly).Run(args);
