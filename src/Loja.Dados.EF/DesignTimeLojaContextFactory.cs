using Microsoft.EntityFrameworkCore.Design;

namespace Loja.Dados.EF;

/// <summary>
/// Usada só pelas ferramentas do EF (Add-Migration, Update-Database, Remove-Migration),
/// que precisam criar o contexto em tempo de design.
/// </summary>
public sealed class DesignTimeLojaContextFactory : IDesignTimeDbContextFactory<LojaContext>
{
    public LojaContext CreateDbContext(string[] args) =>
        new LojaContextFactory(ConfiguracaoBanco.Padrao).CreateDbContext();
}
