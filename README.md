# Dapper vs Entity Framework Core

Projeto de demonstração do seminário. As mesmas operações são implementadas com **EF Core 10** e com **Dapper**, sobre o mesmo banco **SQLite**, e comparadas em código, comportamento e desempenho.

## Requisitos

- **Visual Studio 2026** (versão 18.0 ou superior). O Visual Studio 2022 não abre projetos .NET 10.
- Carga de trabalho **Desenvolvimento para desktop com .NET** (inclui o .NET 10 SDK e o WPF).
- Windows (a tela WPF só roda no Windows; os outros projetos rodam em qualquer sistema com o .NET 10 SDK).
- De preferência, a solução num caminho curto e sem acentos (por exemplo `C:\src\DapperVsEf`): o BenchmarkDotNet gera e compila um projeto dentro de `bin`.

## Primeiros passos (uma vez só)

1. Abra `DapperVsEf.slnx` no Visual Studio e compile (**Ctrl+Shift+B**). Os pacotes NuGet são baixados sozinhos.
2. Crie a migration inicial. Abra **Ferramentas → Gerenciador de Pacotes do NuGet → Console do Gerenciador de Pacotes**, escolha **Loja.Dados.EF** em *Projeto padrão* e rode:

   ```powershell
   Add-Migration Inicial -StartupProject Loja.Demo
   ```

   Isso cria a pasta `Migrations` dentro de `Loja.Dados.EF`. A migration não vem pronta de propósito: ela é gerada pela ferramenta, como num projeto real.
3. Clique com o botão direito em **Loja.Demo → Definir como Projeto de Inicialização** e aperte **F5**. Na primeira execução, o banco é criado e recebe os dados de exemplo (10.000 clientes, 50.000 pedidos, 200.000 itens). Leva cerca de 15 segundos num Intel Core 7 240H e pode demorar mais em máquinas mais lentas.
4. Rode os testes (**Teste → Gerenciador de Testes → Executar Todos os Testes**). Eles confirmam que EF e Dapper devolvem o mesmo conteúdo antes de qualquer medição. Se o Windows bloquear os testes (Smart App Control), rode-os pelo terminal com `dotnet run --project src/Loja.Testes`.
5. No Demo, escolha a opção **2** e confira que o SQL gerado pelo EF usa um parâmetro. O `ToQueryString()` do SQLite mostra o valor do parâmetro numa linha `.param set @cidade 'Curitiba'`, antes da consulta. O que importa é a linha do `WHERE` usar `@cidade` (`WHERE "c"."Cidade" = @cidade`), e não o valor `'Curitiba'` escrito direto. Os benchmarks dependem disso para comparar EF e Dapper em condições iguais.

Sem o Visual Studio, pelo terminal, na pasta da solução:

```bash
dotnet tool install --global dotnet-ef --version "10.*"
dotnet ef migrations add Inicial --project src/Loja.Dados.EF --startup-project src/Loja.Demo
dotnet run --project src/Loja.Demo
dotnet test
```

O `dotnet test` usa o Microsoft Testing Platform, ativado na seção `test` do `global.json` (o .NET 10 exige essa opção para projetos de teste desse tipo).

## Os projetos

| Projeto | O que tem |
| --- | --- |
| `Loja.Dominio` | As classes `Cliente`, `Pedido`, `ItemPedido`, `ClienteResumo` e a interface `IClienteRepositorio` |
| `Loja.Dados.EF` | `LojaContext`, `ClienteRepositorioEf`, as migrations e o que cuida do banco: `ConfiguracaoBanco` (onde fica o arquivo), `LojaContextFactory` (cria os contextos), `InicializadorBanco` (migrations e cópia do banco) e `GeradorDeDados` (dados de exemplo) |
| `Loja.Dados.Dapper` | `ClienteRepositorioDapper` e todo o SQL do lado Dapper (`SqlDapper`). Não depende do EF |
| `Loja.Demo` | Console com uma opção por cena do vídeo |
| `Loja.Desktop` | Tela WPF do "um DbContext por janela", com uma ViewModel |
| `Loja.Benchmarks` | Medições com BenchmarkDotNet e a medição da primeira consulta |
| `Loja.Testes` | Confere que EF e Dapper devolvem o mesmo conteúdo, que o Dapper lê datas e decimais corretamente e que as variantes dos benchmarks são equivalentes |

## Decisões de projeto

O código aplica Clean Code e SOLID onde resolvem um problema real deste projeto, e deixa de fora o que não resolve (YAGNI e KISS).

**Aplicado:**
- **Responsabilidade única:** o que antes era uma classe só (`Banco`) virou `ConfiguracaoBanco`, `LojaContextFactory`, `InicializadorBanco` e `GeradorDeDados`, uma responsabilidade cada.
- **Inversão de dependência:** os repositórios recebem as dependências pelo construtor (o do EF recebe `IDbContextFactory<LojaContext>`, a abstração do próprio EF). Cada aplicativo monta seus objetos num lugar só: `Program.cs` no Demo, `App.xaml.cs` na tela WPF, a classe `Ambiente` nos benchmarks e o construtor de cada classe de teste.
- **Substituição de Liskov:** os testes de equivalência usam só `IClienteRepositorio` e verificam que uma implementação substitui a outra em tudo o que o contrato promete. A única diferença conhecida, o preenchimento do `Id` depois de inserir (só o EF faz), está fora do contrato: é documentada na interface e tem um teste próprio.
- **Interface pequena:** `IClienteRepositorio` tem só as cinco operações que os dois lados implementam.
- **Separação de responsabilidades na tela:** a janela WPF só repassa os cliques para a `ClientesViewModel`.

**Deixado de fora, de propósito:**
- **Contêiner de injeção de dependência e arquivo de configuração:** a composição manual tem três linhas por aplicativo.
- **Repositório genérico e Unit of Work:** o `DbContext` já é uma Unit of Work.
- **`async`:** o Microsoft.Data.Sqlite executa os métodos assíncronos de forma síncrona.
- **Interfaces para classes com uma implementação só:** a conexão do Dapper, por exemplo, recebe só a connection string, porque trocar de banco não é requisito.
- **`ICommand` na tela WPF:** para três botões, o repasse direto do clique é mais simples.
- **Abstrações nos benchmarks:** eles usam as classes concretas, porque o objetivo é medir as ferramentas, e uma camada a mais entraria na medição.

## Como rodar cada parte

**Demonstração (`Loja.Demo`):** F5 e escolha a cena no menu.

1. A mesma consulta nos dois (clientes de uma cidade, com pedidos)
2. O SQL que o EF gera (`ToQueryString`)
3. N+1: uma consulta dentro de um laço, nos dois lados, com o log do EF
4. Leitura do e-mail pelos dois lados (cena do refactor, abaixo)
5. Abordagem híbrida: EF grava e Dapper lê na mesma transação

**Tela WPF (`Loja.Desktop`):** rode o `Loja.Demo` antes, na primeira vez (ele cria o banco). Depois defina o `Loja.Desktop` como projeto de inicialização e aperte F5. Clique nos botões na ordem 1, 2, 3:

1. *Alterar por fora* muda o e-mail do cliente 1 direto no banco, com o repositório Dapper (simula outro usuário).
2. *Consultar de novo* refaz a consulta com o **mesmo** contexto. A linha de status mostra o e-mail que está na memória: continua o antigo, porque o EF mantém os objetos que já estavam rastreados.
3. *Recarregar* cria um contexto novo e mostra o valor atual.

**Benchmarks (`Loja.Benchmarks`):**

1. Mude a configuração da barra de ferramentas de *Debug* para **Release** (o BenchmarkDotNet recusa rodar em Debug).
2. Defina `Loja.Benchmarks` como projeto de inicialização e rode com **Ctrl+F5**.
3. Escolha a classe no menu: `BuscaPorIdBenchmarks`, `ListagemBenchmarks`, `RelacionamentoBenchmarks` ou `InsercaoBenchmarks`. Cada uma leva alguns minutos; a de inserção é a mais lenta, de propósito.
4. Nas classes com categorias, a coluna *Ratio* compara cada variante com a linha de base da mesma categoria. Na `ListagemBenchmarks`, a hipótese H2 (EF padrão contra EF sem rastreamento e com projeção) compara categorias diferentes: calcule a razão à mão a partir da coluna *Mean*.
5. Os resultados ficam em `BenchmarkDotNet.Artifacts/results`, inclusive em CSV para montar o gráfico do slide 10.
6. Feche os outros programas enquanto mede e anote o modelo do processador para o slide.

Primeira consulta (cold start): em **Propriedades do projeto → Depurar → Abrir a interface do usuário de perfis de inicialização**, coloque `--primeira-consulta` em *Argumentos de linha de comando*. Ou, pelo terminal:

```bash
dotnet run -c Release --project src/Loja.Benchmarks -- --primeira-consulta
```

São duas medições feitas de jeitos diferentes: este modo mede o aquecimento num processo novo (no EF, a *segunda* consulta ainda faz parte dele, porque o DI interno e a reflexão só geram código otimizado na segunda vez: cerca de 700 ms, 50 ms e 10 ms nas três primeiras consultas, depois menos de 1 ms), e o BenchmarkDotNet (`BuscaPorIdBenchmarks`) mede a consulta já aquecida.

## Roteiro da cena do refactor (slide 8)

Grave a tela em cada passo. Use a opção **4** do `Loja.Demo` para ver o efeito.

1. **Antes:** rode a opção 4. Os dois lados mostram o e-mail do cliente 1.
2. **Refactor:** em `Loja.Dominio/Cliente.cs`, clique em `Email`, aperte **Ctrl+R, Ctrl+R** e renomeie para `EmailPrincipal`. Compile: tudo compila.
3. **Executar antes da migration:** rode a opção 4.
   - No início, o EF avisa que o modelo tem mudanças sem migration e não atualiza o banco.
   - **Dapper:** o e-mail volta vazio, sem nenhum erro. O `SELECT ... Email` em `SqlDapper.cs` não foi alterado pelo refactor.
   - **EF:** erro explícito, porque a coluna `EmailPrincipal` ainda não existe.
4. **Migration:** rode `Add-Migration RenomearEmail -StartupProject Loja.Demo` e **abra o arquivo gerado** em `Loja.Dados.EF/Migrations`. Veja o método `Up()`: saiu `RenameColumn` ou `DropColumn` + `AddColumn`? **Anote o resultado: ele decide a fala do integrante 2.** Se sair `DropColumn` + `AddColumn`, troque à mão por `RenameColumn` antes de continuar, senão os e-mails são apagados. Corrija também o método `Down()`, que desfaz a migration.
5. **Depois da migration:** rode de novo (a migration é aplicada no início) e escolha a opção 4.
   - **EF:** volta a funcionar.
   - **Dapper:** agora dá erro explícito, porque a coluna `Email` não existe mais. Só volta a funcionar quando alguém corrigir o SQL à mão.

Para comentar no vídeo: o refactor também não alcança o `{Binding Email}` do XAML da tela WPF nem o `UPDATE ... SET Email` do `SqlDapper.cs`. Depois do rename, os testes de equivalência falham, o que é esperado: são os testes pegando o que o compilador não pega.

**Para voltar ao estado inicial:**

1. Feche os programas e apague o arquivo do banco e os arquivos auxiliares: `loja.db`, `loja.db-wal` e `loja.db-shm` (abaixo).
2. Rode `Remove-Migration -StartupProject Loja.Demo`. Isso apaga a migration `RenomearEmail` e desfaz o `LojaContextModelSnapshot.cs`.
3. Renomeie `EmailPrincipal` de volta para `Email` (Ctrl+R, Ctrl+R).

Na próxima execução, o banco é recriado do zero.

## Onde fica o banco

`%LOCALAPPDATA%\DapperVsEf\loja.db` (por exemplo, `C:\Users\<você>\AppData\Local\DapperVsEf\loja.db`). Todos os projetos usam esse mesmo arquivo. O benchmark de inserção e o teste de inserção trabalham numa cópia, para não alterá-lo.

## Problemas comuns

| Sintoma | O que fazer |
| --- | --- |
| "Nenhuma migration encontrada" | Faltou o passo 2 dos primeiros passos (`Add-Migration Inicial`) |
| O EF avisa que o modelo tem mudanças pendentes | O modelo mudou e falta uma migration. É o esperado no passo 3 da cena do refactor |
| O programa fica parado em "Preparando o banco" depois de ter sido fechado à força | Feche tudo e apague os arquivos do banco (`loja.db`, `-wal` e `-shm`); na próxima execução ele é recriado |
| Os testes não rodam e aparece "An Application Control policy has blocked this file" | O Smart App Control do Windows bloqueou os testes. Rode-os com `dotnet run --project src/Loja.Testes` |
| A grade da tela WPF aparece vazia | Veja a janela **Saída** do Visual Studio: erros de binding do XAML aparecem lá, não na compilação |
| BenchmarkDotNet reclama de assembly "non-optimized" ou de DEBUG | Mude a configuração para **Release** |
| O projeto não abre ou não reconhece `net10.0` | Atualize para o Visual Studio 2026 (18.0 ou superior) |
