using System.Globalization;
using Loja.Dominio;

namespace Loja.Testes;

/// <summary>
/// Transforma resultados em linhas de texto, ordenadas por Id, para comparar
/// o conteúdo devolvido pelos dois lados (e não só a quantidade).
/// </summary>
internal static class Comparar
{
    public static string Linha(Cliente c) => $"{c.Id}|{c.Nome}|{c.Email}|{c.Cidade}";

    public static List<string> Linhas(IEnumerable<Cliente> clientes) =>
        clientes.OrderBy(c => c.Id).Select(Linha).ToList();

    public static List<string> Resumos(IEnumerable<ClienteResumo> resumos) =>
        resumos.OrderBy(r => r.Id).Select(r => $"{r.Id}|{r.Nome}|{r.Cidade}").ToList();

    public static List<string> Pedidos(IEnumerable<Cliente> clientes) =>
        clientes
            .OrderBy(c => c.Id)
            .SelectMany(c => c.Pedidos
                .OrderBy(p => p.Id)
                .Select(p => string.Create(
                    CultureInfo.InvariantCulture,
                    $"{c.Id}|{p.Id}|{p.ClienteId}|{p.Data:O}|{p.Total:F2}")))
            .ToList();
}
