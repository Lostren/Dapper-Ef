using System.Diagnostics;
using Dapper;
using Loja.Dados.Dapper;
using Loja.Dados.EF;
using Loja.Dominio;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Loja.Demo;

/// <summary>
/// Uma cena por opção do menu, na ordem em que aparecem no vídeo.
/// As cenas 1 e 4 comparam os dois lados pela interface comum. As cenas 2, 3 e 5 mostram
/// o EF "por dentro" (SQL gerado, comandos executados, transação), então usam o contexto.
/// </summary>
public class Cenas
{
    private readonly IClienteRepositorio _ef;
    private readonly IClienteRepositorio _dapper;
    private readonly IDbContextFactory<LojaContext> _fabricaComLog;
    private readonly ConfiguracaoBanco _configuracao;

    public Cenas(
        IClienteRepositorio ef,
        IClienteRepositorio dapper,
        IDbContextFactory<LojaContext> fabricaComLog,
        ConfiguracaoBanco configuracao)
    {
        ArgumentNullException.ThrowIfNull(ef);
        ArgumentNullException.ThrowIfNull(dapper);
        ArgumentNullException.ThrowIfNull(fabricaComLog);
        ArgumentNullException.ThrowIfNull(configuracao);

        _ef = ef;
        _dapper = dapper;
        _fabricaComLog = fabricaComLog;
        _configuracao = configuracao;
    }

    // 1. Slides 6 e 8: a mesma pergunta respondida pelos dois.
    public void ConsultaLadoALado()
    {
        const string cidade = GeradorDeDados.CidadeDeExemplo;

        var cronometro = Stopwatch.StartNew();
        var viaEf = _ef.ListarComPedidos(cidade);
        var tempoEf = cronometro.Elapsed;

        cronometro.Restart();
        var viaDapper = _dapper.ListarComPedidos(cidade);
        var tempoDapper = cronometro.Elapsed;

        Console.WriteLine($"Clientes de {cidade} com os pedidos:");
        Console.WriteLine($"  EF Core: {viaEf.Count} clientes, {viaEf.Sum(c => c.Pedidos.Count)} pedidos ({tempoEf.TotalMilliseconds:F1} ms)");
        Console.WriteLine($"  Dapper:  {viaDapper.Count} clientes, {viaDapper.Sum(c => c.Pedidos.Count)} pedidos ({tempoDapper.TotalMilliseconds:F1} ms)");

        var exemplo = viaDapper.FirstOrDefault();
        if (exemplo is not null)
            Console.WriteLine($"  Exemplo: {exemplo.Nome} ({exemplo.Email}) tem {exemplo.Pedidos.Count} pedidos.");

        Saida.Nota("Tempos de uma execução só, incluindo a primeira vez de cada um. " +
                   "Os números para comparar vêm do projeto Loja.Benchmarks.");
    }

    // 2. Slide 8: o SQL que o EF gera para a consulta acima.
    public void SqlGerado()
    {
        // Variável local, e não constante: assim o EF gera um parâmetro, como faria com um valor
        // vindo da tela. Com uma constante, o valor iria escrito direto no SQL.
        var cidade = GeradorDeDados.CidadeDeExemplo;

        using var db = _fabricaComLog.CreateDbContext();
        var consulta = db.Clientes
            .Include(c => c.Pedidos)
            .Where(c => c.Cidade == cidade);

        Console.WriteLine("LINQ: db.Clientes.Include(c => c.Pedidos).Where(c => c.Cidade == cidade)");
        Console.WriteLine();
        Console.WriteLine("SQL gerado pelo EF:");
        Console.WriteLine(consulta.ToQueryString());
    }

    // 3. Slide 12: N+1 com uma consulta explícita dentro do laço, igual nos dois lados.
    public void NMaisUm()
    {
        const int quantidade = 5;

        Console.WriteLine($"--- EF Core: {quantidade} clientes e, para cada um, uma consulta de pedidos (log ligado) ---");
        using (var db = _fabricaComLog.CreateDbContext())
        {
            var clientes = db.Clientes.AsNoTracking().OrderBy(c => c.Id).Take(quantidade).ToList();
            foreach (var cliente in clientes)
            {
                var pedidos = db.Pedidos.Count(p => p.ClienteId == cliente.Id);
                Console.WriteLine($">> {cliente.Nome}: {pedidos} pedidos");
            }
        }
        Saida.Nota($"Conte os comandos no log: 1 para os clientes + {quantidade} para os pedidos = {quantidade + 1}.");

        Console.WriteLine();
        Console.WriteLine("--- Dapper: o mesmo laço ---");
        var comandos = 0;
        using (var conn = new SqliteConnection(_configuracao.ConnString))
        {
            var clientes = conn.Query<Cliente>(SqlDapper.ListarClientes, new { quantidade }).AsList();
            comandos++;
            foreach (var cliente in clientes)
            {
                var pedidos = conn.ExecuteScalar<int>(SqlDapper.ContarPedidosDoCliente, new { id = cliente.Id });
                comandos++;
                Console.WriteLine($">> {cliente.Nome}: {pedidos} pedidos");
            }
        }
        Saida.Nota($"O Dapper também executou {comandos} comandos: N+1 não é problema só do EF.");

        Console.WriteLine();
        Console.WriteLine("--- O jeito certo no EF: uma consulta só, com projeção ---");
        using (var db = _fabricaComLog.CreateDbContext())
        {
            var resumo = db.Clientes
                .OrderBy(c => c.Id)
                .Take(quantidade)
                .Select(c => new { c.Nome, Pedidos = c.Pedidos.Count })
                .ToList();
            foreach (var linha in resumo)
                Console.WriteLine($">> {linha.Nome}: {linha.Pedidos} pedidos");
        }
    }

    // 4. Slide 8: a sequência do refactor. Rode antes e depois de cada passo do README.
    public void LeituraDoEmail()
    {
        const int id = 1;
        Console.WriteLine($"Lendo o cliente {id} pelos dois lados...");

        MostrarEmail("Dapper: ", () => _dapper.ObterPorId(id));
        MostrarEmail("EF Core:", () => _ef.ObterPorId(id));
    }

    private static void MostrarEmail(string lado, Func<Cliente?> ler)
    {
        try
        {
            var email = ler()?.Email;
            Console.WriteLine($"  {lado} e-mail = {email ?? "(vazio, e nenhum erro foi lançado)"}");
        }
        catch (Exception ex)
        {
            Saida.Aviso($"  {lado} ERRO - {ex.Message}");
        }
    }

    // 5. Slide 11: EF para gravar, Dapper para ler, na mesma conexão e transação.
    public void Hibrida()
    {
        const string cidade = GeradorDeDados.CidadeDeExemplo;

        using var db = _fabricaComLog.CreateDbContext();
        using var transacao = db.Database.BeginTransaction();

        var novo = new Cliente { Nome = "Cliente Híbrido", Email = "hibrido@loja.com", Cidade = cidade };
        db.Clientes.Add(novo);
        db.SaveChanges();
        Console.WriteLine($"EF gravou o cliente {novo.Id} (transação ainda aberta).");

        var conn = db.Database.GetDbConnection();
        var total = conn.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM Clientes WHERE Cidade = @cidade",
            new { cidade },
            transacao.GetDbTransaction());
        Console.WriteLine($"Dapper, na mesma transação, já conta o cliente novo: {total} clientes em {cidade}.");

        transacao.Rollback();
        Saida.Nota("Transação desfeita: o banco continua como estava.");
    }
}
