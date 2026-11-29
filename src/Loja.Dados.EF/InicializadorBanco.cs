using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Loja.Dados.EF;

/// <summary>
/// Ciclo de vida do arquivo do banco: preparar (estrutura pelas migrations e dados de exemplo),
/// copiar e apagar.
/// </summary>
public static class InicializadorBanco
{
    /// <summary>
    /// Aplica as migrations pendentes e, se o banco estiver vazio, gera os dados de exemplo.
    /// Desde o EF 9, <c>Migrate()</c> lança InvalidOperationException se o modelo mudou
    /// e ainda não existe migration para a mudança.
    /// </summary>
    public static void Preparar(ConfiguracaoBanco configuracao)
    {
        ArgumentNullException.ThrowIfNull(configuracao);

        Directory.CreateDirectory(configuracao.Pasta);
        var fabrica = new LojaContextFactory(configuracao);

        using (var db = fabrica.CreateDbContext())
        {
            if (!db.Database.GetMigrations().Any())
                throw new InvalidOperationException(
                    "Nenhuma migration encontrada. Rode 'Add-Migration Inicial -StartupProject Loja.Demo' " +
                    "no Console do Gerenciador de Pacotes antes de executar (veja o README).");

            db.Database.Migrate();

            if (db.Clientes.Any())
                return;
        }

        GeradorDeDados.Gerar(fabrica);
    }

    /// <summary>
    /// Copia um banco para outro arquivo com a API de backup do SQLite. Ao contrário de copiar
    /// o arquivo, ela leva também o que ainda está no arquivo -wal (o EF cria o banco em modo WAL).
    /// Usado pelo benchmark de inserção e pelo teste de inserção, que não podem alterar o banco principal.
    /// </summary>
    public static void Copiar(ConfiguracaoBanco origem, ConfiguracaoBanco destino)
    {
        ArgumentNullException.ThrowIfNull(origem);
        ArgumentNullException.ThrowIfNull(destino);

        Apagar(destino); // também fecha as conexões do pool, senão o destino ficaria em uso

        using var conexaoOrigem = new SqliteConnection(origem.ConnString);
        using var conexaoDestino = new SqliteConnection(destino.ConnString);
        conexaoOrigem.Open();
        conexaoDestino.Open();
        conexaoOrigem.BackupDatabase(conexaoDestino);
    }

    /// <summary>Apaga o arquivo do banco e os arquivos auxiliares do modo WAL.</summary>
    public static void Apagar(ConfiguracaoBanco configuracao)
    {
        ArgumentNullException.ThrowIfNull(configuracao);

        SqliteConnection.ClearAllPools();
        File.Delete(configuracao.Arquivo);
        File.Delete(configuracao.Arquivo + "-wal");
        File.Delete(configuracao.Arquivo + "-shm");
    }
}
