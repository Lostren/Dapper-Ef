using Loja.Dados.EF;

namespace Loja.Benchmarks;

/// <summary>
/// O que todas as medições compartilham, criado uma vez só por processo.
/// Os benchmarks usam as classes concretas de propósito: o objetivo é medir as ferramentas,
/// e uma camada extra (interface, injeção de dependência) entraria na medição.
/// </summary>
internal static class Ambiente
{
    public static readonly ConfiguracaoBanco Configuracao = ConfiguracaoBanco.Padrao;

    public static readonly string ConnString = Configuracao.ConnString;

    // Sem log: se ficasse ligado, só o EF pagaria o custo de escrever no console.
    public static readonly LojaContextFactory Fabrica = new(Configuracao);
}
