using System.Globalization;
using Dapper;
using Loja.Dados.EF;
using Loja.Dominio;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Loja.Testes;

/// <summary>
/// O SQLite não tem tipo de data nem de decimal: o EF grava os dois como texto.
/// O Dapper precisa converter esse texto de volta, e um Windows em português usa
/// vírgula como separador decimal. Este teste confere a leitura nas duas culturas
/// antes de qualquer medição (se falhar, a correção é um type handler do Dapper).
/// </summary>
[TestClass]
public class LeituraDeTiposTests
{
    private const int PedidosConferidos = 50;

    [TestMethod]
    [DataRow("en-US")]
    [DataRow("pt-BR")]
    public void Dapper_le_Data_e_Total_igual_ao_EF(string cultura)
    {
        var configuracao = ConfiguracaoBanco.Padrao;
        var anterior = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(cultura);

        try
        {
            using var db = new LojaContextFactory(configuracao).CreateDbContext();
            var viaEf = db.Pedidos.AsNoTracking().OrderBy(p => p.Id).Take(PedidosConferidos).ToList();

            using var conn = new SqliteConnection(configuracao.ConnString);
            var viaDapper = conn
                .Query<Pedido>(
                    "SELECT Id, ClienteId, Data, Total FROM Pedidos ORDER BY Id LIMIT @quantidade",
                    new { quantidade = PedidosConferidos })
                .AsList();

            Assert.AreEqual(viaEf.Count, viaDapper.Count);
            for (var i = 0; i < viaEf.Count; i++)
            {
                Assert.AreEqual(viaEf[i].Data, viaDapper[i].Data, $"Data do pedido {viaEf[i].Id} ({cultura})");
                Assert.AreEqual(viaEf[i].Total, viaDapper[i].Total, $"Total do pedido {viaEf[i].Id} ({cultura})");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
    }
}
