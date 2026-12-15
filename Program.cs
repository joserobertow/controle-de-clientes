namespace CrediFacil;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var db = new Database();
        db.BackupSeNecessario();
        Application.Run(new MainForm(db));
    }
}
