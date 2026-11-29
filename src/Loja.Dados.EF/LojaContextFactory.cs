using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Loja.Dados.EF;

/// <summary>
/// Cria contextos para um banco. As opções são montadas uma vez só, no construtor,
/// como num aplicativo real; cada contexto criado é uma unidade de trabalho curta.
/// Implementa a abstração do próprio EF (<see cref="IDbContextFactory{TContext}"/>),
/// então quem consome não depende desta classe concreta.
/// </summary>
public sealed class LojaContextFactory : IDbContextFactory<LojaContext>
{
    private readonly DbContextOptions<LojaContext> _opcoes;

    /// <param name="configuracao">Qual arquivo de banco usar.</param>
    /// <param name="logSql">
    /// Opcional: recebe o texto de cada comando SQL executado. Quem decide para onde
    /// o log vai (console, arquivo) é o aplicativo, não a biblioteca de dados.
    /// </param>
    public LojaContextFactory(ConfiguracaoBanco configuracao, Action<string>? logSql = null)
    {
        ArgumentNullException.ThrowIfNull(configuracao);

        var builder = new DbContextOptionsBuilder<LojaContext>().UseSqlite(configuracao.ConnString);

        if (logSql is not null)
            builder.LogTo(logSql, new[] { RelationalEventId.CommandExecuted });

        _opcoes = builder.Options;
    }

    public LojaContext CreateDbContext() => new(_opcoes);
}
