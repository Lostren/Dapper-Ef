using System.Windows;
using Loja.Dados.Dapper;
using Loja.Dados.EF;

namespace Loja.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var configuracao = ConfiguracaoBanco.Padrao;

        try
        {
            // Rode o Loja.Demo antes, na primeira vez: ele cria o banco e gera os dados.
            InicializadorBanco.Preparar(configuracao);

            // Composição: o único lugar do aplicativo que conhece as classes concretas.
            // Fica dentro do try porque a ViewModel já consulta o banco ao ser criada.
            var viewModel = new ClientesViewModel(
                new LojaContextFactory(configuracao),
                outroUsuario: new ClienteRepositorioDapper(configuracao.ConnString));

            new MainWindow(viewModel).Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Não foi possível abrir a tela",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown();
        }
    }
}
