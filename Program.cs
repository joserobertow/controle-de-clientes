namespace CrediFacil;

internal static class Program
{
    private const string NomeMutex = @"Local\CrediFacilControleDeVendas";

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => RegistrarErro(e.Exception, "Interface");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => RegistrarErro(e.ExceptionObject as Exception, "Aplicativo");

        using var mutex = new Mutex(true, NomeMutex, out var primeiraInstancia);
        if (!primeiraInstancia)
        {
            MessageBox.Show("O Controle de Vendas já está aberto neste computador.", "Controle de Vendas",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var db = new Database();
            db.BackupSeNecessario();
            Application.Run(new MainForm(db));
        }
        catch (Exception ex)
        {
            RegistrarErro(ex, "Inicialização");
        }
        finally
        {
            try { mutex.ReleaseMutex(); } catch { /* encerrando mesmo sem ser dono do mutex */ }
        }
    }

    private static string PastaLog => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrediFacil", "logs");

    private static string CaminhoLog => Path.Combine(PastaLog, $"erros-{DateTime.Today:yyyy-MM-dd}.log");

    private static void RegistrarErro(Exception ex, string origem)
    {
        var detalhes = ex?.ToString() ?? "(erro sem detalhes)";
        try
        {
            Directory.CreateDirectory(PastaLog);
            File.AppendAllText(CaminhoLog,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{origem}]{Environment.NewLine}{detalhes}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { /* se nem o log puder ser gravado, ainda mostramos a mensagem */ }

        var mensagem = origem == "Inicialização"
            ? $"Não foi possível iniciar o Controle de Vendas.\n\nDetalhes gravados em:\n{CaminhoLog}"
            : $"Ocorreu um erro inesperado, mas o aplicativo continuará aberto.\n\nDetalhes gravados em:\n{CaminhoLog}";
        try
        {
            MessageBox.Show(mensagem, "Controle de Vendas", MessageBoxButtons.OK,
                origem == "Inicialização" ? MessageBoxIcon.Error : MessageBoxIcon.Warning);
        }
        catch { /* sem interface disponível para mostrar a mensagem */ }
    }
}
