using System.Diagnostics;
using System.Globalization;
using ClosedXML.Excel;

namespace CrediFacil;

public static class WhatsAppHelper
{
    private static readonly CultureInfo CulturaBr = new("pt-BR");

    public static string NormalizePhone(string phone)
    {
        var digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        if (digits.StartsWith("55") && (digits.Length == 12 || digits.Length == 13)) return digits;
        if (digits.Length == 10 || digits.Length == 11) return "55" + digits;
        return digits; // já formatado por quem chamou
    }

    /// <summary>Telefone válido para wa.me: DDD + número (10 ou 11 dígitos, com ou sem o prefixo 55).</summary>
    public static bool TelefoneValido(string phone)
    {
        var digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length == 0) return false;
        if (digits.StartsWith("55") && (digits.Length == 12 || digits.Length == 13)) digits = digits[2..];
        return digits.Length == 10 || digits.Length == 11;
    }

    public static string TipoTemplatePara(ParcelaPendente p)
    {
        var hoje = DateTime.Today;
        if (p.Vencimento.Date < hoje) return "vencido";
        if (p.Vencimento.Date == hoje) return "dia_vencimento";
        return "antes_vencimento";
    }

    public static string MontarMensagem(string template, ParcelaPendente p)
    {
        return template
            .Replace("{nome}", (p.ClienteNome ?? "").Split(' ')[0])
            .Replace("{produto}", p.Produto)
            .Replace("{numero}", p.Numero.ToString())
            .Replace("{valorParcela}", p.Valor.ToString("N2", CulturaBr))
            .Replace("{valorParcelaSaldo}", p.SaldoParcela.ToString("N2", CulturaBr))
            .Replace("{vencimento}", p.Vencimento.ToString("dd/MM/yyyy", CulturaBr))
            .Replace("{saldo}", p.SaldoCliente.ToString("N2", CulturaBr));
    }

    public static string MontarConfirmacao(string template, Cliente cliente, Venda venda, Pagamento pag)
    {
        return template
            .Replace("{nome}", (cliente.Nome ?? "").Split(' ')[0])
            .Replace("{produto}", venda.Produto)
            .Replace("{valorPagamento}", pag.Valor.ToString("N2", CulturaBr))
            .Replace("{dataPagamento}", pag.DataPagamento.ToString("dd/MM/yyyy", CulturaBr))
            .Replace("{saldo}", cliente.SaldoDevedor.ToString("N2", CulturaBr));
    }

    public static string Url(Cliente cliente, string mensagem) => MontarUrl(cliente.Nome, cliente.Telefone, mensagem);

    public static string Url(ParcelaPendente p, string mensagem) => MontarUrl(p.ClienteNome, p.Telefone, mensagem);

    private static string MontarUrl(string nome, string telefone, string mensagem)
    {
        if (!TelefoneValido(telefone))
            throw new ArgumentException($"O telefone/WhatsApp de {nome} está incompleto. Corrija o cadastro (DDD + número) para abrir o WhatsApp.");
        return $"https://wa.me/{NormalizePhone(telefone)}?text={Uri.EscapeDataString(mensagem)}";
    }

    public static void Abrir(string url)
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}

public static class ExcelMirror
{
    public static void Regenerate(Database db, string caminhoExcel)
    {
        if (string.IsNullOrWhiteSpace(caminhoExcel)) return;
        var dir = Path.GetDirectoryName(caminhoExcel);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        using var wb = new XLWorkbook();
        var wsC = wb.Worksheets.Add("Clientes");
        wsC.Cell(1, 1).Value = "ID"; wsC.Cell(1, 2).Value = "Nome";
        wsC.Cell(1, 3).Value = "TelefoneWhatsApp"; wsC.Cell(1, 4).Value = "Endereco";
        wsC.Cell(1, 5).Value = "Email"; wsC.Cell(1, 6).Value = "SaldoDevedor";
        var row = 2;
        foreach (var cl in db.ListClientes(""))
        {
            wsC.Cell(row, 1).Value = cl.Id; wsC.Cell(row, 2).Value = cl.Nome;
            wsC.Cell(row, 3).Value = cl.Telefone; wsC.Cell(row, 4).Value = cl.Endereco;
            wsC.Cell(row, 5).Value = cl.Email; wsC.Cell(row, 6).Value = (double)cl.SaldoDevedor;
            row++;
        }
        wsC.Columns().AdjustToContents();

        var wsV = wb.Worksheets.Add("VendasParcelas");
        string[] hv = { "VendaID", "Cliente", "Produto", "Parcela", "Vencimento", "Valor", "ValorPago", "SaldoParcela", "Status" };
        for (var i = 0; i < hv.Length; i++) wsV.Cell(1, i + 1).Value = hv[i];
        row = 2;
        foreach (var p in db.ListTodasParcelas())
        {
            wsV.Cell(row, 1).Value = p.VendaId; wsV.Cell(row, 2).Value = p.ClienteNome; wsV.Cell(row, 3).Value = p.Produto;
            wsV.Cell(row, 4).Value = p.Numero; wsV.Cell(row, 5).Value = p.Vencimento;
            wsV.Cell(row, 5).Style.DateFormat.Format = "dd/MM/yyyy";
            wsV.Cell(row, 6).Value = (double)p.Valor; wsV.Cell(row, 7).Value = (double)p.ValorPago;
            wsV.Cell(row, 8).Value = (double)p.SaldoParcela; wsV.Cell(row, 9).Value = p.Status;
            row++;
        }
        wsV.Columns().AdjustToContents();

        var wsP = wb.Worksheets.Add("Pagamentos");
        string[] hp = { "ID", "Data", "Cliente", "VendaID", "Valor", "Forma", "Observacao" };
        for (var i = 0; i < hp.Length; i++) wsP.Cell(1, i + 1).Value = hp[i];
        row = 2;
        foreach (var pg in db.ListPagamentos(DateTime.MinValue, DateTime.MaxValue))
        {
            wsP.Cell(row, 1).Value = pg.Id; wsP.Cell(row, 2).Value = pg.DataPagamento;
            wsP.Cell(row, 2).Style.DateFormat.Format = "dd/MM/yyyy";
            wsP.Cell(row, 3).Value = pg.ClienteNome; wsP.Cell(row, 4).Value = pg.VendaId;
            wsP.Cell(row, 5).Value = (double)pg.Valor; wsP.Cell(row, 6).Value = pg.Forma; wsP.Cell(row, 7).Value = pg.Observacao;
            row++;
        }
        wsP.Columns().AdjustToContents();

        var tmp = caminhoExcel + ".tmp.xlsx";
        wb.SaveAs(tmp);
        File.Copy(tmp, caminhoExcel, overwrite: true);
        try { File.Delete(tmp); } catch { /* arquivo temporário pode ficar bloqueado pelo OneDrive/Excel aberto */ }
    }

    public static void ExportarRelatorio(Database db, string caminho, DateTime de, DateTime ate)
    {
        using var wb = new XLWorkbook();
        var wsC = wb.Worksheets.Add("SaldosPorCliente");
        wsC.Cell(1, 1).Value = "Cliente"; wsC.Cell(1, 2).Value = "Telefone"; wsC.Cell(1, 3).Value = "SaldoDevedor";
        var row = 2;
        foreach (var cl in db.ListClientes("").Where(c => c.SaldoDevedor > 0.001m).OrderByDescending(c => c.SaldoDevedor))
        {
            wsC.Cell(row, 1).Value = cl.Nome; wsC.Cell(row, 2).Value = cl.Telefone;
            wsC.Cell(row, 3).Value = (double)cl.SaldoDevedor; row++;
        }
        wsC.Columns().AdjustToContents();

        var wsP = wb.Worksheets.Add("PagamentosPeriodo");
        string[] hp = { "Data", "Cliente", "VendaID", "Valor", "Forma", "Observacao" };
        for (var i = 0; i < hp.Length; i++) wsP.Cell(1, i + 1).Value = hp[i];
        row = 2;
        foreach (var pg in db.ListPagamentos(de, ate))
        {
            wsP.Cell(row, 1).Value = pg.DataPagamento; wsP.Cell(row, 1).Style.DateFormat.Format = "dd/MM/yyyy";
            wsP.Cell(row, 2).Value = pg.ClienteNome; wsVCell(wsP, row, 3, pg.VendaId);
            wsP.Cell(row, 4).Value = (double)pg.Valor; wsP.Cell(row, 5).Value = pg.Forma; wsP.Cell(row, 6).Value = pg.Observacao;
            row++;
        }
        wsP.Columns().AdjustToContents();

        var wsA = wb.Worksheets.Add("HistoricoAvisosWhatsApp");
        string[] ha = { "Data", "Cliente", "Tipo", "Canal", "Mensagem" };
        for (var i = 0; i < ha.Length; i++) wsA.Cell(1, i + 1).Value = ha[i];
        row = 2;
        foreach (var av in db.ListAvisos(de, ate))
        {
            wsA.Cell(row, 1).Value = av.CriadoEm; wsA.Cell(row, 1).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            wsA.Cell(row, 2).Value = av.ClienteNome; wsA.Cell(row, 3).Value = av.Tipo;
            wsA.Cell(row, 4).Value = av.Canal; wsA.Cell(row, 5).Value = av.Mensagem;
            row++;
        }
        wsA.Columns().AdjustToContents();
        wb.SaveAs(caminho);
    }

    private static void wsVCell(IXLWorksheet ws, int r, int c, int v) => ws.Cell(r, c).Value = v;
}
