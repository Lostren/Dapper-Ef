using Loja.Dados.Dapper;
using Loja.Dados.EF;
using Loja.Demo;
using Loja.Dominio;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// Composição: o único lugar do aplicativo que conhece as classes concretas.
var configuracao = ConfiguracaoBanco.Padrao;
var fabricaComLog = new LojaContextFactory(configuracao, logSql: Console.WriteLine);
IClienteRepositorio repositorioEf = new ClienteRepositorioEf(new LojaContextFactory(configuracao));
IClienteRepositorio repositorioDapper = new ClienteRepositorioDapper(configuracao.ConnString);
var cenas = new Cenas(repositorioEf, repositorioDapper, fabricaComLog, configuracao);

Console.WriteLine("Preparando o banco (na primeira vez, gera os dados de exemplo; leva cerca de 15 segundos, mais em máquinas lentas)...");
try
{
    InicializadorBanco.Preparar(configuracao);
    Console.WriteLine($"Banco pronto em {configuracao.Arquivo}");
}
catch (InvalidOperationException ex)
{
    // Acontece na cena do refactor: o modelo mudou e ainda não há migration.
    // O EF recusa atualizar o banco e avisa. A demonstração continua para mostrar o efeito.
    Saida.Aviso("O EF não atualizou o banco:");
    Saida.Aviso(ex.Message);
}

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Dapper vs EF Core: demonstração ===");
    Console.WriteLine("1. A mesma consulta nos dois (clientes de uma cidade, com pedidos)");
    Console.WriteLine("2. O SQL que o EF gera (ToQueryString)");
    Console.WriteLine("3. N+1: uma consulta dentro de um laço, nos dois lados, com o log do EF");
    Console.WriteLine("4. Leitura do e-mail pelos dois lados (cena do refactor)");
    Console.WriteLine("5. Abordagem híbrida: EF grava, Dapper lê na mesma transação");
    Console.WriteLine("0. Sair");
    Console.Write("Opção: ");

    var opcao = Console.ReadLine()?.Trim();
    Console.WriteLine();

    try
    {
        switch (opcao)
        {
            case "1": cenas.ConsultaLadoALado(); break;
            case "2": cenas.SqlGerado(); break;
            case "3": cenas.NMaisUm(); break;
            case "4": cenas.LeituraDoEmail(); break;
            case "5": cenas.Hibrida(); break;
            case "0" or null: return; // null: fim da entrada padrão (por exemplo, entrada redirecionada)
            default: Console.WriteLine("Opção inválida."); break;
        }
    }
    catch (Exception ex)
    {
        Saida.Erro(ex);
    }
}
