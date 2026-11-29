using System.Diagnostics;
using System.Globalization;
using Dapper;
using Loja.Dados.Dapper;
using Loja.Dados.EF;
using Loja.Dominio;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Loja.Benchmarks;

/// <summary>
/// H7: o BenchmarkDotNet aquece tudo antes de medir e esconde o custo da primeira consulta
/// (no EF, montar o modelo). Num app desktop, é esse tempo que o usuário sente ao abrir a
/// primeira tela. Aqui cada medição roda num processo novo.
/// Uso: Loja.Benchmarks --primeira-consulta
/// </summary>
public static class PrimeiraConsulta
{
    public const string Argumento = "--primeira-consulta";
    private const int Repeticoes = 5;

    public static void Executar(string[] args, ConfiguracaoBanco configuracao)
    {
        ArgumentNullException.ThrowIfNull(configuracao);

        var alvo = args.SkipWhile(a => a != Argumento).Skip(1).FirstOrDefault();

        if (alvo is "ef" or "dapper")
            MedirNesteProcesso(alvo, configuracao);  // processo filho: mede e devolve os números
        else
            Comparar(configuracao);                   // processo pai: dispara os filhos e resume
    }

    private static void MedirNesteProcesso(string alvo, ConfiguracaoBanco configuracao)
    {
        // A fábrica do EF é criada DENTRO da medição: carregar o EF e montar as opções
        // faz parte do que o usuário espera ao abrir a primeira tela.
        var connString = configuracao.ConnString; // lida uma vez, fora da medição

        var cronometro = Stopwatch.StartNew();
        var fabrica = alvo == "ef" ? new LojaContextFactory(configuracao) : null;
        Consultar(fabrica, connString);
        var primeira = cronometro.Elapsed.TotalMilliseconds;

        // A segunda consulta ainda faz parte do aquecimento do EF: o DI interno e a reflexão
        // só geram código otimizado na segunda vez que são usados. Medido com instrumentação
        // temporária: cerca de 700 ms, 50 ms e 10 ms nas três primeiras consultas, depois menos
        // de 1 ms. O custo de uma consulta aquecida é medido pelo BenchmarkDotNet
        // (BuscaPorIdBenchmarks), não por este modo.
        cronometro.Restart();
        Consultar(fabrica, connString);
        var segunda = cronometro.Elapsed.TotalMilliseconds;

        // Formato invariável para o processo pai ler, em qualquer idioma do Windows.
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{primeira};{segunda}"));
    }

    /// <summary>Com fábrica, consulta pelo EF; sem fábrica, pelo Dapper.</summary>
    private static void Consultar(LojaContextFactory? fabricaEf, string connString)
    {
        // Variável local: o EF a transforma em parâmetro, como o @id do Dapper.
        // Uma constante ou um campo static readonly iriam escritos direto no SQL.
        var id = 1;

        if (fabricaEf is not null)
        {
            using var db = fabricaEf.CreateDbContext();
            _ = db.Clientes.AsNoTracking().FirstOrDefault(c => c.Id == id);
        }
        else
        {
            using var conn = new SqliteConnection(connString);
            _ = conn.QueryFirstOrDefault<Cliente>(SqlDapper.ClientePorId, new { id });
        }
    }

    private static void Comparar(ConfiguracaoBanco configuracao)
    {
#if DEBUG
        Console.WriteLine("Aviso: compilado em Debug. Use a configuração Release para números confiáveis.");
#endif
        InicializadorBanco.Preparar(configuracao);
        SqliteConnection.ClearAllPools();

        Console.WriteLine($"Primeira consulta num processo novo (média de {Repeticoes} processos):");

        foreach (var alvo in new[] { "dapper", "ef" })
        {
            var medicoes = Enumerable.Range(0, Repeticoes).Select(_ => MedirEmProcessoNovo(alvo)).ToList();
            var primeira = medicoes.Average(m => m.Primeira);
            var segunda = medicoes.Average(m => m.Segunda);

            Console.WriteLine($"  {alvo,-6}: primeira {primeira,8:F1} ms | segunda {segunda,7:F2} ms");
        }
    }

    private static (double Primeira, double Segunda) MedirEmProcessoNovo(string alvo)
    {
        var executavel = Environment.ProcessPath
            ?? throw new InvalidOperationException("Não foi possível descobrir o caminho do executável.");

        var info = new ProcessStartInfo(executavel)
        {
            RedirectStandardOutput = true,
            UseShellExecute = false
        };

        // Se foi iniciado como "dotnet Loja.Benchmarks.dll", o filho precisa da dll também.
        if (Path.GetFileNameWithoutExtension(executavel).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            info.ArgumentList.Add(typeof(PrimeiraConsulta).Assembly.Location);

        info.ArgumentList.Add(Argumento);
        info.ArgumentList.Add(alvo);

        using var processo = Process.Start(info)
            ?? throw new InvalidOperationException("Não foi possível iniciar o processo de medição.");
        var saida = processo.StandardOutput.ReadToEnd().Trim();
        processo.WaitForExit();

        var partes = saida.Split(';');
        if (processo.ExitCode != 0 || partes.Length != 2)
            throw new InvalidOperationException(
                $"O processo de medição ({alvo}) falhou com código {processo.ExitCode}. Saída: {saida}");

        return (double.Parse(partes[0], CultureInfo.InvariantCulture),
                double.Parse(partes[1], CultureInfo.InvariantCulture));
    }
}
