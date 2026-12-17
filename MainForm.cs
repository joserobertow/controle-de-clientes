namespace CrediFacil;

public class MainForm : Form
{
    private readonly Database _db;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 60 * 60 * 1000 };
    private readonly List<Panel> _paginas = new();
    private readonly List<Button> _navBotoes = new();
    private Label _lblSubClientes = new();
    private Label _lblPreviewMsg = new();
    private readonly List<decimal> _semanasRecebimentos = new();
    private readonly Label _lblRelSaldoTotal = new();
    private readonly Label _lblRelRecebido = new();
    private readonly Label _lblRelAvisos = new();
    private Panel _chartRecebimentos = new();

    // Dashboard
    private readonly Label _lblReceber = new();
    private readonly Label _lblVencido = new();
    private readonly Label _lblProximos = new();
    private readonly Label _lblRecebidoMes = new();
    private readonly Label _subReceber = new();
    private readonly Label _subVencido = new();
    private readonly Label _subProximos = new();
    private readonly Label _subRecebido = new();
    private readonly DataGridView _gridInad = NovoGrid();
    private readonly DataGridView _gridProx = NovoGrid();

    // Clientes
    private readonly TextBox _txtBuscaCliente = new();
    private readonly TextBox _txtCNome = new();
    private readonly TextBox _txtCTelefone = new();
    private readonly TextBox _txtCEndereco = new();
    private readonly TextBox _txtCEmail = new();
    private readonly TextBox _txtCObs = new();
    private readonly DataGridView _gridClientes = NovoGrid();
    private int _clienteSel;
    private int _paginaClientes;
    private Label _lblPaginacaoClientes = new();
    private Panel _pnlVazioClientes = new() { Visible = false };
    private Panel _pnlVazioVendas = new() { Visible = false };

    // Vendas
    private readonly ComboBox _comboClienteVenda = new();
    private readonly TextBox _txtProduto = new();
    private readonly NumericUpDown _numValorTotal = Num(999999999m);
    private readonly NumericUpDown _numEntrada = Num(999999999m);
    private readonly DateTimePicker _dtVenda = Dt();
    private readonly ComboBox _comboFormaVenda = Cmb("Fiado", "Parcelado", "À vista", "Crediário");
    private readonly NumericUpDown _numParcelas = Num(120, 1);
    private readonly DateTimePicker _dtPrimeira = Dt();
    private readonly TextBox _txtObsVenda = new();
    private readonly DataGridView _gridVendas = NovoGrid();
    private List<Cliente> _clientesParaCombo = new();
    private int _vendaEmEdicao;
    private Button _btnSalvarVenda = new();
    private readonly Label _lblDicaVencimento = new();

    // Pagamentos
    private readonly ComboBox _comboVendaPag = new();
    private readonly DateTimePicker _dtPagData = Dt();
    private readonly NumericUpDown _numPagValor = Num(999999999m);
    private readonly List<RadioButton> _formaPagBotoes = new();
    private readonly TextBox _txtPagObs = new();
    private readonly DataGridView _gridPagamentos = NovoGrid();
    private readonly DateTimePicker _dtPagDe = DtFiltro();
    private readonly DateTimePicker _dtPagAte = DtFiltro();
    private List<Venda> _vendasParaCombo = new();
    private int _ultimoPagamentoId;

    // Avisos
    private readonly RadioButton _radTodos = new() { Text = "Todos pendentes", Checked = true };
    private readonly RadioButton _radVencidos = new() { Text = "Só vencidos" };
    private readonly RadioButton _radProximos = new() { Text = "Próximos do vencimento" };
    private readonly DataGridView _gridAvisos = NovoGrid();

    // Relatórios
    private readonly DateTimePicker _dtRelDe = DtFiltro();
    private readonly DateTimePicker _dtRelAte = DtFiltro();
    private readonly DataGridView _gridRelSaldos = NovoGrid();
    private readonly DataGridView _gridRelPag = NovoGrid();
    private readonly DataGridView _gridRelAvisos = NovoGrid();

    // Configurações
    private readonly TextBox _txtExcelPath = new();
    private readonly TextBox _txtBackupPath = new();
    private readonly NumericUpDown _numDiasAlerta = Num(365, 3);
    private readonly NumericUpDown _numValorAlerta = Num(999999999m, 1000m);
    private readonly ComboBox _comboTemplate = Cmb("antes_vencimento", "dia_vencimento", "vencido", "confirmacao_pagamento");
    private readonly TextBox _txtTemplate = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly CheckBox _chkAlertas = new() { Appearance = Appearance.Button, Text = "🔔 Alertas ativados", TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

    public MainForm(Database db)
    {
        _db = db;
        Text = "Controle de Vendas";
        try
        {
            using var iconeStream = typeof(MainForm).Assembly.GetManifestResourceStream("CrediFacil.app.ico");
            if (iconeStream != null) Icon = new Icon(iconeStream);
        }
        catch { /* mantém o ícone padrão do executável */ }
        Width = 1220; Height = 780;
        MinimumSize = new Size(1100, 720);
        BackColor = Color.FromArgb(242, 247, 243);
        Font = new Font("Segoe UI", 9.5f);
        _dtRelDe.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _dtPagDe.Value = _dtRelDe.Value;

        _paginas.AddRange(new[]
        {
            MontarDashboard(), MontarClientes(), MontarVendas(), MontarPagamentos(),
            MontarAvisos(), MontarRelatorios(), MontarConfig()
        });

        var conteudo = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(246, 247, 242), Padding = new Padding(14) };
        foreach (var pagina in _paginas)
        {
            pagina.Dock = DockStyle.Fill;
            pagina.BackColor = Color.FromArgb(246, 247, 242);
            conteudo.Controls.Add(pagina);
            pagina.Visible = false;
        }

        var sidebar = new Panel { Dock = DockStyle.Left, Width = 218, BackColor = Color.FromArgb(11, 43, 33) };
        var cabecalhoSidebar = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.FromArgb(8, 35, 27) };
        try
        {
            using var iconeSidebarStream = typeof(MainForm).Assembly.GetManifestResourceStream("CrediFacil.app.ico");
            if (iconeSidebarStream != null)
            {
                using var iconeSidebar = new Icon(iconeSidebarStream);
                cabecalhoSidebar.Controls.Add(new PictureBox { Image = iconeSidebar.ToBitmap(), Left = 14, Top = 16, Width = 44, Height = 44, SizeMode = PictureBoxSizeMode.StretchImage });
            }
        }
        catch { /* mantém só o texto no cabeçalho da sidebar */ }
        cabecalhoSidebar.Controls.Add(new Label { Text = "Controle de\nVendas", Left = 64, Top = 8, AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 14f, FontStyle.Bold) });
        cabecalhoSidebar.Controls.Add(new Label { Text = "Fiado e crediário", Left = 66, Top = 55, AutoSize = true, ForeColor = Color.FromArgb(167, 196, 181), Font = new Font("Segoe UI", 8.5f) });
        var nav = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 360, Padding = new Padding(10, 12, 10, 10) };
        string[] itensNav = { "🏠 Dashboard", "👥 Clientes", "🧾 Vendas / Dívidas", "💰 Pagamentos", "💬 Avisos / WhatsApp", "📊 Relatórios", "⚙️ Configurações" };
        for (var i = 0; i < itensNav.Length; i++)
        {
            var indice = i;
            var btn = new Button
            {
                Text = itensNav[i], Width = 198, Height = 40, TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10.5f), FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 2, 0, 2),
                Padding = new Padding(10, 0, 0, 0), BackColor = Color.FromArgb(11, 43, 33), ForeColor = Color.FromArgb(214, 233, 222)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(20, 70, 54);
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(27, 94, 64);
            btn.Click += (_, _) => SelecionarAba(indice);
            _navBotoes.Add(btn);
            nav.Controls.Add(btn);
        }
        var rodapeSidebar = new Label
        {
            Dock = DockStyle.Bottom, Height = 34, Text = $"v{VersaoApp()} • Uso local",
            ForeColor = Color.FromArgb(127, 166, 147), Font = new Font("Segoe UI", 8.5f),
            Padding = new Padding(14, 0, 0, 8), TextAlign = ContentAlignment.BottomLeft
        };
        sidebar.Controls.Add(nav);
        sidebar.Controls.Add(rodapeSidebar);
        sidebar.Controls.Add(cabecalhoSidebar);
        Controls.Add(conteudo);
        Controls.Add(sidebar);
        SelecionarAba(0);
        _timer.Tick += (_, _) =>
        {
            try { _db.BackupSeNecessario(); RefreshDashboard(); RefreshAvisos(); }
            catch { /* verificação periódica não deve travar o app */ }
        };
        _timer.Start();

        Load += (_, _) =>
        {
            CarregarConfigNosCampos();
            RefreshAll();
            try { ExcelMirror.Regenerate(_db, _db.GetConfig("caminho_excel")); } catch { }
        };
    }

    // ---------- Helpers de UI ----------
    private static string VersaoApp()
    {
        var versao = Application.ProductVersion ?? "";
        var mais = versao.IndexOf('+');
        if (mais >= 0) versao = versao[..mais];
        return string.IsNullOrWhiteSpace(versao) ? "1.0.9" : versao.Trim();
    }

    private static NumericUpDown Num(decimal max, decimal padrao = 0)
    {
        return new NumericUpDown { DecimalPlaces = 2, Minimum = 0, Maximum = max, Value = padrao, Width = 140 };
    }

    private static DateTimePicker Dt() => new() { Format = DateTimePickerFormat.Short, Width = 140 };
    private static DateTimePicker DtFiltro() => new() { Format = DateTimePickerFormat.Short, Width = 130 };

    private static ComboBox Cmb(params string[] itens)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        c.Items.AddRange(itens);
        if (c.Items.Count > 0) c.SelectedIndex = 0;
        return c;
    }

    private static Button Btn(string texto, Action acao)
    {
        var icone = "";
        var fundo = Color.White;
        var frente = Color.FromArgb(20, 83, 45);
        var borda = Color.FromArgb(22, 163, 74);
        if (texto.Contains("Excluir")) { icone = "🗑️ "; fundo = Color.FromArgb(220, 38, 38); frente = Color.White; borda = Color.FromArgb(153, 27, 27); }
        else if (texto.Contains("WhatsApp")) { icone = "📲 "; fundo = Color.FromArgb(22, 163, 74); frente = Color.White; }
        else if (texto.Contains("Salvar") || texto.Contains("Registrar") || texto.Contains("Exportar")) { icone = texto.Contains("Registrar") ? "💵 " : texto.Contains("Exportar") ? "📤 " : "💾 "; fundo = Color.FromArgb(22, 163, 74); frente = Color.White; }
        else if (texto.Contains("backup")) { icone = "🔒 "; fundo = Color.FromArgb(14, 116, 144); frente = Color.White; borda = Color.FromArgb(8, 47, 73); }
        else if (texto.Contains("Atualizar") || texto.Contains("Regenerar")) icone = "🔄 ";
        else if (texto.Contains("Novo")) icone = "➕ ";
        else if (texto.Contains("Ir para")) icone = "➡️ ";
        var b = new Button
        {
            Text = icone + texto, AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            BackColor = fundo, ForeColor = frente, FlatStyle = FlatStyle.Flat, Margin = new Padding(4, 3, 4, 3)
        };
        b.FlatAppearance.BorderColor = borda;
        b.FlatAppearance.BorderSize = 1;
        b.Click += (_, _) => { try { acao(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning); } };
        return b;
    }

    private static void AddRow(Panel p, int linha, string rotulo, Control controle, int larguraControle = 320)
    {
        var y = 10 + linha * 34;
        p.Controls.Add(new Label { Text = rotulo, Left = 10, Top = y + 3, Width = 170, AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(20, 83, 45) });
        controle.Left = 185; controle.Top = y; controle.Width = larguraControle;
        p.Controls.Add(controle);
    }

    private static DataGridView NovoGrid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
            ColumnHeadersHeight = 26,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White, GridColor = Color.FromArgb(209, 213, 219),
            EnableHeadersVisualStyles = false, RowTemplate = { Height = 23 }
        };
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(22, 163, 74);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        g.DefaultCellStyle.Font = new Font("Segoe UI", 9.5f);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(187, 247, 208);
        g.DefaultCellStyle.SelectionForeColor = Color.Black;
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244);
        return g;
    }

    private static void Esconder(DataGridView g, params string[] colunas)
    {
        foreach (var c in colunas) if (g.Columns.Contains(c)) g.Columns[c].Visible = false;
    }

    private static void Renomear(DataGridView g, params (string Col, string Titulo)[] mapa)
    {
        foreach (var (col, titulo) in mapa) if (g.Columns.Contains(col)) g.Columns[col].HeaderText = titulo;
    }

    private Panel Topo(int altura) => new() { Dock = DockStyle.Top, Height = altura, Padding = new Padding(8), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

    private static Panel Secao(string titulo, DataGridView grid)
    {
        var p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        grid.Dock = DockStyle.Fill;
        p.Controls.Add(grid);
        p.Controls.Add(new Label
        {
            Text = titulo, Dock = DockStyle.Top, Height = 26, AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.FromArgb(220, 252, 231),
            ForeColor = Color.FromArgb(20, 83, 45), Font = new Font("Segoe UI", 10f, FontStyle.Bold), Padding = new Padding(6, 0, 0, 0)
        });
        return p;
    }

    private void RefreshExcelMirror()
    {
        try { ExcelMirror.Regenerate(_db, _db.GetConfig("caminho_excel")); }
        catch (Exception ex)
        {
            MessageBox.Show($"Não consegui atualizar a planilha do Excel agora (ela pode estar aberta no Excel/OneDrive):\n{ex.Message}\n\nFeche a planilha e tente novamente em Configurações → Regenerar Excel.",
                "Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SelecionarAba(int indice)
    {
        if (indice < 0 || indice >= _paginas.Count) return;
        for (var i = 0; i < _paginas.Count; i++) _paginas[i].Visible = i == indice;
        _paginas[indice].BringToFront();
        for (var i = 0; i < _navBotoes.Count; i++)
        {
            var sel = i == indice;
            _navBotoes[i].BackColor = sel ? Color.FromArgb(22, 101, 72) : Color.FromArgb(11, 43, 33);
            _navBotoes[i].ForeColor = sel ? Color.White : Color.FromArgb(214, 233, 222);
            _navBotoes[i].Font = new Font("Segoe UI", 10.5f, sel ? FontStyle.Bold : FontStyle.Regular);
        }
    }

    private Panel Cabecalho(string titulo, string subtitulo, out Label lblSubtitulo, string textoBotao = null, Action acaoBotao = null)
    {
        var p = new Panel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(2, 4, 2, 6) };
        p.Controls.Add(new Label { Text = titulo, Left = 2, Top = 2, AutoSize = true, Font = new Font("Segoe UI", 17f, FontStyle.Bold), ForeColor = Color.FromArgb(11, 43, 33) });
        lblSubtitulo = new Label { Text = subtitulo, Left = 3, Top = 32, AutoSize = true, Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(100, 116, 139) };
        p.Controls.Add(lblSubtitulo);
        if (textoBotao != null)
        {
            var btn = Btn(textoBotao, acaoBotao ?? (() => { }));
            p.Controls.Add(btn);
            p.Resize += (_, _) => { btn.Left = Math.Max(0, p.Width - btn.Width - 4); btn.Top = 6; };
        }
        return p;
    }

    private void RefreshAll()
    {
        RefreshClientesCombo();
        RefreshClientes();
        RefreshVendas();
        RefreshPagamentosFiltro();
        RefreshDashboard();
        RefreshAvisos();
        RefreshRelatorios();
    }

    // ---------- Dashboard ----------
    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(int w, int h, int r)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddArc(0, 0, r, r, 180, 90);
        path.AddArc(w - r, 0, r, r, 270, 90);
        path.AddArc(w - r, h - r, r, r, 0, 90);
        path.AddArc(0, h - r, r, r, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void Arredondar(Control c, int r = 12)
    {
        using var path = RoundedPath(c.Width, c.Height, r);
        c.Region = new Region(path);
    }

    private Panel MontarDashboard()
    {
        var page = new Panel { BackColor = Color.FromArgb(246, 247, 242) };
        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 104, Padding = new Padding(2, 8, 2, 8) };
        var coresCards = new[]
        {
            Color.FromArgb(22, 163, 74), Color.FromArgb(220, 38, 38),
            Color.FromArgb(217, 119, 6), Color.FromArgb(13, 148, 136)
        };
        var subs = new[] { _subReceber, _subVencido, _subProximos, _subRecebido };
        var indiceCard = 0;
        foreach (var (lbl, titulo) in new[]
                 {
                     (_lblReceber, "💰 Total a receber"), (_lblVencido, "🚨 Total vencido"),
                     (_lblProximos, "⏰ Próximos vencimentos"), (_lblRecebidoMes, "✅ Recebido no mês")
                 })
        {
            var cor = coresCards[indiceCard];
            var sub = subs[indiceCard];
            indiceCard++;
            var box = new Panel { Width = 228, Height = 86, BackColor = Color.White, Margin = new Padding(4) };
            Arredondar(box);
            box.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(226, 232, 240));
                using var path = RoundedPath(box.Width - 1, box.Height - 1, 12);
                e.Graphics.DrawPath(pen, path);
            };
            box.Controls.Add(new Label { Text = titulo.ToUpperInvariant(), Left = 12, Top = 9, AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
            lbl.Left = 12; lbl.Top = 30; lbl.AutoSize = true; lbl.Font = new Font("Segoe UI", 17f, FontStyle.Bold); lbl.ForeColor = cor;
            box.Controls.Add(lbl);
            sub.Left = 12; sub.Top = 62; sub.AutoSize = true; sub.Font = new Font("Segoe UI", 8.5f); sub.ForeColor = Color.FromArgb(100, 116, 139);
            box.Controls.Add(sub);
            topo.Controls.Add(box);
        }
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 560 };
        split.Panel1.Controls.Add(Secao("🚨 Clientes inadimplentes (parcelas vencidas)", _gridInad));
        split.Panel2.Controls.Add(Secao("⏰ Próximos vencimentos", _gridProx));
        split.HandleCreated += (_, _) => split.BeginInvoke(new Action(() =>
        {
            try { split.SplitterDistance = Math.Max(200, split.Width * 55 / 100); } catch { }
        }));
        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Atualizar dashboard", RefreshDashboard));
        page.Controls.Add(split);
        page.Controls.Add(botoes);
        page.Controls.Add(topo);
        var cultura = new System.Globalization.CultureInfo("pt-BR");
        var dataStr = DateTime.Today.ToString("dddd, dd 'de' MMMM 'de' yyyy", cultura);
        if (dataStr.Length > 0) dataStr = char.ToUpper(dataStr[0]) + dataStr[1..];
        var cab = Cabecalho("Dashboard", dataStr, out _, "Nova venda", () => SelecionarAba(2));
        var btnCab = cab.Controls.OfType<Button>().FirstOrDefault();
        if (btnCab != null) { btnCab.Text = "+ Nova venda"; btnCab.BackColor = Color.FromArgb(22, 163, 74); btnCab.ForeColor = Color.White; }
        var lblUser = new Label { Text = "👤 " + Environment.UserName, AutoSize = true, Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(71, 85, 105) };
        cab.Controls.Add(lblUser);
        cab.Resize += (_, _) =>
        {
            lblUser.Top = 14;
            lblUser.Left = Math.Max(0, cab.Width - lblUser.Width - (btnCab?.Width ?? 0) - 18);
        };
        page.Controls.Add(cab);
        return page;
    }
    private void RefreshDashboard()
    {
        var d = _db.GetDashboard();
        _lblReceber.Text = d.TotalAReceber.ToString("C2");
        _lblVencido.Text = d.TotalVencido.ToString("C2");
        _lblProximos.Text = d.TotalProximos.ToString("C2");
        _lblRecebidoMes.Text = d.RecebidoMes.ToString("C2");

        var pend = _db.ListParcelasPendentes();
        var hojeDash = DateTime.Today;
        var clientesComSaldo = _db.ListClientes("").Count(c => c.SaldoDevedor > 0.001m);
        _subReceber.Text = clientesComSaldo == 0 ? "Nenhum cliente com saldo" : $"{clientesComSaldo} clientes com saldo";
        _subVencido.Text = d.ClientesInadimplentes == 0 ? "Nenhum cliente em atraso" : $"{d.ClientesInadimplentes} clientes em atraso";
        var qtdProximas = pend.Count(p => p.Vencimento.Date >= hojeDash && p.Vencimento.Date <= hojeDash.AddDays(_db.DiasAlerta));
        _subProximos.Text = qtdProximas == 0 ? "Nenhuma parcela próxima" : $"{qtdProximas} parcelas";
        var inicioMes = new DateTime(hojeDash.Year, hojeDash.Month, 1);
        var recebidoAnterior = _db.ListPagamentos(inicioMes.AddMonths(-1), inicioMes.AddDays(-1)).Sum(x => x.Valor);
        if (recebidoAnterior > 0)
        {
            var pct = (d.RecebidoMes - recebidoAnterior) * 100m / recebidoAnterior;
            _subRecebido.Text = $"{(pct >= 0 ? "↑" : "↓")} {Math.Abs(pct):F0}% vs mês anterior";
            _subRecebido.ForeColor = pct >= 0 ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
        }
        else
        {
            _subRecebido.Text = "sem base do mês anterior";
            _subRecebido.ForeColor = Color.FromArgb(100, 116, 139);
        }
        var vencidas = pend.Where(p => p.Status.StartsWith("Vencida")).ToList();
        _gridInad.DataSource = vencidas
            .GroupBy(p => p.ClienteId)
            .Select(g => new ClienteInadimplente
            {
                Cliente = g.First().ClienteNome,
                Telefone = g.First().Telefone,
                ParcelasVencidas = g.Count(),
                ValorEmAtraso = g.Sum(x => x.SaldoParcela),
                SaldoTotalCliente = g.First().SaldoCliente
            }).OrderByDescending(x => x.ValorEmAtraso).ToList();
        Renomear(_gridInad, ("Cliente", "Cliente"), ("Telefone", "WhatsApp"), ("ParcelasVencidas", "Parcelas vencidas"),
            ("ValorEmAtraso", "Valor em atraso"), ("SaldoTotalCliente", "Saldo total"));

        var hoje = DateTime.Today;
        _gridProx.DataSource = pend
            .Where(p => p.Vencimento.Date >= hoje && p.Vencimento.Date <= hoje.AddDays(_db.DiasAlerta))
            .OrderBy(p => p.Vencimento).ToList();
        Esconder(_gridProx, "ParcelaId", "VendaId", "ClienteId", "SaldoCliente", "Status", "Telefone", "ValorPago", "SaldoCliente", "Selecionado");
        Renomear(_gridProx, ("ClienteNome", "Cliente"), ("Produto", "Produto"), ("Numero", "Nº"),
            ("Vencimento", "Vence"), ("SaldoParcela", "Saldo"), ("Valor", "Valor parcela"));
    }

    // ---------- Clientes ----------
    private Panel MontarClientes()
    {
        var page = new Panel { BackColor = Color.FromArgb(246, 247, 242) };
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 420 };

        var cardForm = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(10) };
        var campos = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        AddRow(campos, 0, "Nome completo *:", _txtCNome, 290);
        AddRow(campos, 1, "Telefone / WhatsApp *:", _txtCTelefone, 290);
        AddRow(campos, 2, "Endereço:", _txtCEndereco, 290);
        AddRow(campos, 3, "E-mail:", _txtCEmail, 290);
        AddRow(campos, 4, "Observação:", _txtCObs, 290);
        var botoesForm = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(2, 8, 2, 8), BackColor = Color.White };
        botoesForm.Controls.Add(Btn("Novo / Limpar", LimparCliente));
        botoesForm.Controls.Add(Btn("Salvar cliente", SalvarCliente));
        botoesForm.Controls.Add(Btn("Excluir cliente", ExcluirCliente));
        cardForm.Controls.Add(campos);
        cardForm.Controls.Add(botoesForm);
        cardForm.Controls.Add(new Label { Text = "Novo cliente", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Color.FromArgb(11, 43, 33) });
        split.Panel1.Controls.Add(cardForm);

        var cardLista = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(8) };
        var buscaPanel = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.White };
        buscaPanel.Controls.Add(new Label { Text = "🔎 Buscar:", Left = 6, Top = 11, AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(20, 83, 45) });
        _txtBuscaCliente.Left = 82; _txtBuscaCliente.Top = 7; _txtBuscaCliente.Width = 330;
        buscaPanel.Controls.Add(_txtBuscaCliente);
        _txtBuscaCliente.TextChanged += (_, _) => RefreshClientes();
        _pnlVazioClientes = PainelVazio("📭 Nenhum cliente cadastrado ainda.", "Adicionar primeiro cliente", () => _txtCNome.Focus());
        var paginacao = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(8), BackColor = Color.White };
        _lblPaginacaoClientes = new Label { AutoSize = true, Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(71, 85, 105), Margin = new Padding(0, 6, 12, 0) };
        paginacao.Controls.Add(_lblPaginacaoClientes);
        paginacao.Controls.Add(Btn("‹ Anterior", () => { if (_paginaClientes > 0) { _paginaClientes--; RefreshClientes(true); } }));
        paginacao.Controls.Add(Btn("Próxima ›", () => { _paginaClientes++; RefreshClientes(true); if (_gridClientes.Rows.Count == 0 && _paginaClientes > 0) { _paginaClientes--; RefreshClientes(true); } }));
        cardLista.Controls.Add(_gridClientes);
        cardLista.Controls.Add(_pnlVazioClientes);
        cardLista.Controls.Add(paginacao);
        cardLista.Controls.Add(buscaPanel);
        split.Panel2.Controls.Add(cardLista);
        split.HandleCreated += (_, _) => split.BeginInvoke(new Action(() =>
        {
            try { split.SplitterDistance = Math.Max(260, split.Width * 42 / 100); } catch { }
        }));
        page.Controls.Add(split);
        _gridClientes.CellDoubleClick += (_, _) => CarregarClienteSelecionado();
        _gridClientes.SelectionChanged += (_, _) => CarregarClienteSelecionado();
        _gridClientes.CellPainting += GridClientes_CellPainting;
        page.Controls.Add(Cabecalho("Clientes", "Cadastre e acompanhe seus clientes", out var subCli));
        _lblSubClientes = subCli;
        return page;
    }

    private Panel PainelVazio(string mensagem, string textoBotao, Action acao)
    {
        var p = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(10, 6, 10, 6), BackColor = Color.FromArgb(240, 253, 244), Visible = false };
        p.Controls.Add(new Label { Text = mensagem, AutoSize = true, Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(71, 85, 105), Margin = new Padding(0, 7, 10, 0) });
        p.Controls.Add(Btn(textoBotao, acao));
        return p;
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedRectPath(Rectangle r, int raio)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var d = raio * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void GridClientes_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        var col = _gridClientes.Columns[e.ColumnIndex].Name;
        if (col != "Nome" && col != "Status") return;
        var selecionada = _gridClientes.Rows[e.RowIndex].Selected;
        var fundo = selecionada ? Color.FromArgb(187, 247, 208) : (e.RowIndex % 2 == 0 ? Color.White : Color.FromArgb(240, 253, 244));
        using (var bg = new SolidBrush(fundo)) e.Graphics.FillRectangle(bg, e.CellBounds);
        var texto = _gridClientes.Rows[e.RowIndex].Cells[e.ColumnIndex].Value?.ToString() ?? "";
        if (col == "Status")
        {
            var corFundo = texto == "Atrasado" ? Color.FromArgb(254, 226, 226)
                : texto == "Vence em breve" ? Color.FromArgb(254, 243, 199)
                : texto == "Quitado" ? Color.FromArgb(224, 231, 255)
                : Color.FromArgb(220, 252, 231);
            var corTexto = texto == "Atrasado" ? Color.FromArgb(153, 27, 27)
                : texto == "Vence em breve" ? Color.FromArgb(146, 64, 14)
                : texto == "Quitado" ? Color.FromArgb(55, 48, 163)
                : Color.FromArgb(22, 101, 52);
            var rect = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 3, Math.Max(10, e.CellBounds.Width - 16), e.CellBounds.Height - 6);
            using var path = RoundedRectPath(rect, 8);
            using var pincel = new SolidBrush(corFundo);
            e.Graphics.FillPath(pincel, path);
            TextRenderer.DrawText(e.Graphics, texto, new Font("Segoe UI", 8.5f, FontStyle.Bold), rect, corTexto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else
        {
            var cliente = _gridClientes.Rows[e.RowIndex].DataBoundItem as Cliente;
            if (cliente == null) return;
            var partes = cliente.Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var iniciais = partes.Length >= 2 ? $"{partes[0][0]}{partes[^1][0]}".ToUpperInvariant() : cliente.Nome[..Math.Min(2, cliente.Nome.Length)].ToUpperInvariant();
            var paleta = new[] { Color.FromArgb(22, 163, 74), Color.FromArgb(124, 58, 237), Color.FromArgb(217, 119, 6), Color.FromArgb(37, 99, 235), Color.FromArgb(219, 39, 119), Color.FromArgb(13, 148, 136) };
            var cor = paleta[Math.Abs(cliente.Nome.ToLowerInvariant().GetHashCode()) % paleta.Length];
            var circ = new Rectangle(e.CellBounds.X + 5, e.CellBounds.Y + 2, 20, 20);
            using (var pincel = new SolidBrush(cor)) e.Graphics.FillEllipse(pincel, circ);
            TextRenderer.DrawText(e.Graphics, iniciais, new Font("Segoe UI", 7.5f, FontStyle.Bold), circ, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            var rectNome = new Rectangle(e.CellBounds.X + 31, e.CellBounds.Y, e.CellBounds.Width - 35, e.CellBounds.Height);
            TextRenderer.DrawText(e.Graphics, texto, new Font("Segoe UI", 9.5f), rectNome, Color.Black, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        e.Handled = true;
    }
    private void RefreshClientes(bool manterPagina = false)
    {
        var todos = _db.ListClientes(_txtBuscaCliente.Text);
        var totalGeral = _db.ListClientes("").Count;
        _lblSubClientes.Text = totalGeral == 1 ? "1 cliente cadastrado" : $"{totalGeral} clientes cadastrados";
        _pnlVazioClientes.Visible = totalGeral == 0;
        if (!manterPagina) _paginaClientes = 0;
        const int tamPagina = 10;
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(todos.Count / (double)tamPagina));
        if (_paginaClientes >= totalPaginas) _paginaClientes = totalPaginas - 1;
        if (_paginaClientes < 0) _paginaClientes = 0;
        _gridClientes.DataSource = todos.Skip(_paginaClientes * tamPagina).Take(tamPagina).ToList();
        Esconder(_gridClientes, "Id", "Endereco", "Email", "Observacao");
        Renomear(_gridClientes, ("Nome", "Nome"), ("Telefone", "WhatsApp"), ("SaldoDevedor", "Saldo devedor"), ("Status", "Status"));
        foreach (DataGridViewColumn c in _gridClientes.Columns)
            if (c.Name == "SaldoDevedor") c.DefaultCellStyle.Format = "\"R$\" #,##0.00";
        _lblPaginacaoClientes.Text = todos.Count == 0
            ? "Mostrando 0 de 0"
            : $"Mostrando {_paginaClientes * tamPagina + 1}–{Math.Min(todos.Count, (_paginaClientes + 1) * tamPagina)} de {todos.Count}";
    }

    private void RefreshClientesCombo()
    {
        var sel = _comboClienteVenda.SelectedValue;
        _clientesParaCombo = _db.ListClientes("");
        _comboClienteVenda.DataSource = _clientesParaCombo;
        _comboClienteVenda.DisplayMember = "Nome";
        _comboClienteVenda.ValueMember = "Id";
        if (sel != null) _comboClienteVenda.SelectedValue = sel;
    }

    private Cliente ClienteSelecionado() => _gridClientes.CurrentRow?.DataBoundItem as Cliente;

    private void CarregarClienteSelecionado()
    {
        var cl = ClienteSelecionado();
        if (cl == null) return;
        _clienteSel = cl.Id;
        _txtCNome.Text = cl.Nome; _txtCTelefone.Text = cl.Telefone;
        _txtCEndereco.Text = cl.Endereco; _txtCEmail.Text = cl.Email; _txtCObs.Text = cl.Observacao;
    }

    private void LimparCliente()
    {
        _clienteSel = 0;
        _txtCNome.Clear(); _txtCTelefone.Clear(); _txtCEndereco.Clear(); _txtCEmail.Clear(); _txtCObs.Clear();
    }

    private void SalvarCliente()
    {
        if (string.IsNullOrWhiteSpace(_txtCNome.Text)) throw new ArgumentException("Informe o nome do cliente.");
        if (string.IsNullOrWhiteSpace(_txtCTelefone.Text)) throw new ArgumentException("Informe o telefone/WhatsApp do cliente.");
        if (!WhatsAppHelper.TelefoneValido(_txtCTelefone.Text))
            throw new ArgumentException("Telefone/WhatsApp inválido. Informe DDD + número (10 ou 11 dígitos), ex.: (84) 99999-1234.");
        _clienteSel = _db.SaveCliente(new Cliente
        {
            Id = _clienteSel, Nome = _txtCNome.Text, Telefone = _txtCTelefone.Text,
            Endereco = _txtCEndereco.Text, Email = _txtCEmail.Text, Observacao = _txtCObs.Text
        });
        RefreshClientesCombo(); RefreshClientes(); RefreshDashboard(); RefreshExcelMirror();
        MessageBox.Show("Cliente salvo.", "Controle de Vendas");
    }

    private void ExcluirCliente()
    {
        var cl = ClienteSelecionado() ?? throw new ArgumentException("Selecione um cliente na lista.");
        if (MessageBox.Show($"Excluir {cl.Nome}?", "Confirmar", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        _db.DeleteCliente(cl.Id);
        LimparCliente(); RefreshClientesCombo(); RefreshClientes(); RefreshDashboard(); RefreshExcelMirror();
    }

    // ---------- Vendas ----------
    private Panel MontarVendas()
    {
        var page = new Panel { BackColor = Color.FromArgb(246, 247, 242) };
        var top = Topo(354);
        AddRow(top, 0, "Cliente *:", _comboClienteVenda);
        AddRow(top, 1, "Produto ou serviço *:", _txtProduto);
        AddRow(top, 2, "Valor total (R$) *:", _numValorTotal);
        AddRow(top, 3, "Entrada (R$):", _numEntrada);
        AddRow(top, 4, "Data da venda:", _dtVenda);
        AddRow(top, 5, "Forma combinada:", _comboFormaVenda);
        AddRow(top, 6, "Nº de parcelas:", _numParcelas, 140);
        AddRow(top, 7, "1º vencimento:", _dtPrimeira);
        AddRow(top, 8, "Observação:", _txtObsVenda);
        var dicaBox = new Panel { Left = 185, Top = 316, Width = 560, Height = 30, BackColor = Color.FromArgb(255, 251, 235), BorderStyle = BorderStyle.FixedSingle };
        _lblDicaVencimento.Text = "💡 1º vencimento define o dia das próximas parcelas.";
        _lblDicaVencimento.Left = 8; _lblDicaVencimento.Top = 6; _lblDicaVencimento.AutoSize = true;
        _lblDicaVencimento.Font = new Font("Segoe UI", 9f); _lblDicaVencimento.ForeColor = Color.FromArgb(146, 64, 14);
        dicaBox.Controls.Add(_lblDicaVencimento);
        top.Controls.Add(dicaBox);
        _dtPrimeira.ValueChanged += (_, _) => AtualizarDicaVencimento();
        AtualizarDicaVencimento();
        _pnlVazioVendas = PainelVazio("📭 Nenhuma venda cadastrada ainda.", "Nova venda", () => _txtProduto.Focus());

        _btnSalvarVenda = Btn("Salvar venda", SalvarVenda);
        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Novo / Limpar", LimparVendaForm));
        botoes.Controls.Add(_btnSalvarVenda);
        botoes.Controls.Add(Btn("Editar venda", CarregarVendaParaEdicao));
        botoes.Controls.Add(Btn("Excluir venda", ExcluirVenda));
        botoes.Controls.Add(Btn("Ir para Pagamentos", () =>
        {
            var v = _gridVendas.CurrentRow?.DataBoundItem as Venda;
            if (v != null) _comboVendaPag.SelectedValue = v.Id;
            SelecionarAba(3);
        }));
        page.Controls.Add(_gridVendas);
        page.Controls.Add(_pnlVazioVendas);
        page.Controls.Add(botoes);
        page.Controls.Add(top);
        _gridVendas.CellPainting += GridVendas_CellPainting;
        page.Controls.Add(Cabecalho("Vendas / Dívidas", "Registre uma venda e gere as parcelas automaticamente", out _));
        return page;
    }

    private void AtualizarDicaVencimento()
    {
        var d = _dtPrimeira.Value.Date;
        _lblDicaVencimento.Text = $"💡 1º vencimento em {d:dd/MM/yyyy} — as próximas parcelas vencem todo mês no dia {d.Day}.";
    }

    private void LimparVendaForm()
    {
        _vendaEmEdicao = 0;
        _txtProduto.Clear();
        _numValorTotal.Value = 0;
        _numEntrada.Value = 0;
        _dtVenda.Value = DateTime.Today;
        if (_comboFormaVenda.Items.Count > 0) _comboFormaVenda.SelectedIndex = 0;
        _numParcelas.Value = 1;
        _dtPrimeira.Value = DateTime.Today;
        _txtObsVenda.Clear();
        _btnSalvarVenda.Text = "💾 Salvar venda";
        AtualizarDicaVencimento();
    }

    private void GridVendas_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        var coluna = _gridVendas.Columns[e.ColumnIndex].Name;
        if (coluna != "Progresso" && coluna != "Status") return;
        var venda = _gridVendas.Rows[e.RowIndex].DataBoundItem as Venda;
        if (venda == null) return;
        var selecionada = _gridVendas.Rows[e.RowIndex].Selected;
        var fundo = selecionada ? Color.FromArgb(187, 247, 208) : (e.RowIndex % 2 == 0 ? Color.White : Color.FromArgb(240, 253, 244));
        using (var bg = new SolidBrush(fundo)) e.Graphics.FillRectangle(bg, e.CellBounds);
        if (coluna == "Status")
        {
            var texto = venda.Cancelada ? "Cancelada" : "Ativa";
            var (corFundo, corTexto) = venda.Cancelada
                ? (Color.FromArgb(254, 226, 226), Color.FromArgb(153, 27, 27))
                : (Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52));
            var rectBadge = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 3, Math.Max(10, e.CellBounds.Width - 16), e.CellBounds.Height - 6);
            using var pathBadge = RoundedRectPath(rectBadge, 8);
            using var pincelBadge = new SolidBrush(corFundo);
            e.Graphics.FillPath(pincelBadge, pathBadge);
            TextRenderer.DrawText(e.Graphics, texto, new Font("Segoe UI", 8.5f, FontStyle.Bold), rectBadge, corTexto,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.Handled = true;
            return;
        }
        var rect = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 6, Math.Max(20, e.CellBounds.Width - 16), 11);
        using (var pathFundo = RoundedRectPath(rect, 5))
        {
            using var pincelFundo = new SolidBrush(Color.FromArgb(229, 231, 235));
            e.Graphics.FillPath(pincelFundo, pathFundo);
        }
        var largPreenchida = (int)Math.Round(rect.Width * venda.Progresso / 100.0);
        if (largPreenchida > 2)
        {
            var rectFill = new Rectangle(rect.X, rect.Y, largPreenchida, rect.Height);
            using var pathFill = RoundedRectPath(rectFill, 5);
            using var pincelFill = new SolidBrush(venda.Cancelada ? Color.FromArgb(156, 163, 175) : Color.FromArgb(22, 163, 74));
            e.Graphics.FillPath(pincelFill, pathFill);
        }
        TextRenderer.DrawText(e.Graphics, $"{venda.Progresso}%", new Font("Segoe UI", 8f, FontStyle.Bold), e.CellBounds, Color.FromArgb(20, 83, 45), TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis);
        e.Handled = true;
    }

    private void RefreshVendas()
    {
        _vendasParaCombo = _db.ListVendas();
        _pnlVazioVendas.Visible = _vendasParaCombo.Count == 0;
        _gridVendas.DataSource = _vendasParaCombo;
        Esconder(_gridVendas, "Id", "ClienteId", "ValorPago", "FormaPagamento", "NumParcelas", "PrimeiraVencimento", "IntervaloDias", "Observacao", "ValorFinanciado", "DataVenda", "Cancelada");
        Renomear(_gridVendas, ("ClienteNome", "Cliente"), ("Produto", "Produto/serviço"), ("ValorTotal", "Total"),
            ("Entrada", "Entrada"), ("Progresso", "Progresso"), ("Saldo", "Saldo"), ("Status", "Situação"));
        foreach (var col in new[] { "ValorTotal", "Entrada", "Saldo" })
            if (_gridVendas.Columns.Contains(col)) _gridVendas.Columns[col].DefaultCellStyle.Format = "\"R$\" #,##0.00";
        if (_gridVendas.Columns.Contains("Progresso")) _gridVendas.Columns["Progresso"].DefaultCellStyle.Format = "0\"%\"";

        var sel = _comboVendaPag.SelectedValue;
        _comboVendaPag.DataSource = null;
        _comboVendaPag.Items.Clear();
        foreach (var v in _vendasParaCombo.Where(x => x.Saldo > 0.001m && !x.Cancelada))
            _comboVendaPag.Items.Add(new ComboItem(v.Id, $"{v.Id} — {v.ClienteNome} — {v.Produto} (saldo {v.Saldo:C2})"));
        if (sel != null)
        {
            for (var i = 0; i < _comboVendaPag.Items.Count; i++)
                if (_comboVendaPag.Items[i] is ComboItem ci && ci.Id == (int)sel) { _comboVendaPag.SelectedIndex = i; break; }
        }
    }

    private sealed record ComboItem(int Id, string Texto)
    {
        public override string ToString() => Texto;
    }

    private void SalvarVenda()
    {
        if (_comboClienteVenda.SelectedValue == null) throw new ArgumentException("Cadastre/selecione um cliente primeiro.");
        if (string.IsNullOrWhiteSpace(_txtProduto.Text)) throw new ArgumentException("Informe o produto ou serviço vendido.");
        var venda = new Venda
        {
            Id = _vendaEmEdicao,
            ClienteId = Convert.ToInt32(_comboClienteVenda.SelectedValue),
            Produto = _txtProduto.Text,
            ValorTotal = _numValorTotal.Value, Entrada = _numEntrada.Value,
            DataVenda = _dtVenda.Value, FormaPagamento = _comboFormaVenda.Text,
            NumParcelas = (int)_numParcelas.Value, PrimeiraVencimento = _dtPrimeira.Value,
            Observacao = _txtObsVenda.Text
        };
        if (_vendaEmEdicao > 0)
        {
            var idEditada = _vendaEmEdicao;
            _db.AtualizarVenda(venda);
            LimparVendaForm();
            RefreshVendas(); RefreshClientes(); RefreshDashboard(); RefreshAvisos(); RefreshPagamentosFiltro(); RefreshRelatorios(); RefreshExcelMirror();
            MessageBox.Show($"Venda {idEditada} atualizada e parcelas recalculadas.", "Controle de Vendas");
            return;
        }
        var id = _db.SaveVenda(venda);
        LimparVendaForm();
        RefreshVendas(); RefreshClientes(); RefreshDashboard(); RefreshAvisos(); RefreshExcelMirror();
        MessageBox.Show($"Venda {id} salva e parcelas geradas.", "Controle de Vendas");
    }

    private void CarregarVendaParaEdicao()
    {
        var v = _gridVendas.CurrentRow?.DataBoundItem as Venda ?? throw new ArgumentException("Selecione uma venda na lista.");
        if (v.Cancelada) throw new ArgumentException("Venda cancelada não pode ser editada. Lance uma nova venda se precisar.");
        if (_db.VendaTemPagamentos(v.Id))
            throw new ArgumentException("Esta venda já tem pagamentos registrados e não pode ser editada.\n\nPara corrigir, use “Excluir venda” (ela será cancelada, preservando o histórico de pagamentos) e lance outra.");
        _vendaEmEdicao = v.Id;
        _comboClienteVenda.SelectedValue = v.ClienteId;
        _txtProduto.Text = v.Produto;
        _numValorTotal.Value = Math.Clamp(v.ValorTotal, _numValorTotal.Minimum, _numValorTotal.Maximum);
        _numEntrada.Value = Math.Clamp(v.Entrada, _numEntrada.Minimum, _numEntrada.Maximum);
        _dtVenda.Value = v.DataVenda;
        if (!_comboFormaVenda.Items.Contains(v.FormaPagamento)) _comboFormaVenda.Items.Add(v.FormaPagamento);
        _comboFormaVenda.SelectedItem = v.FormaPagamento;
        _numParcelas.Value = Math.Clamp(v.NumParcelas, _numParcelas.Minimum, _numParcelas.Maximum);
        _dtPrimeira.Value = v.PrimeiraVencimento;
        _txtObsVenda.Text = v.Observacao;
        _btnSalvarVenda.Text = $"💾 Salvar alterações (venda {v.Id})";
        AtualizarDicaVencimento();
        _txtProduto.Focus();
    }

    private void ExcluirVenda()
    {
        var v = _gridVendas.CurrentRow?.DataBoundItem as Venda ?? throw new ArgumentException("Selecione uma venda na lista.");
        if (v.Cancelada) throw new ArgumentException("Esta venda já está cancelada.");
        if (_db.VendaTemPagamentos(v.Id))
        {
            var resposta = MessageBox.Show(
                $"A venda {v.Id} ({v.Produto}) já tem pagamentos registrados.\n\nPara não perder esse histórico, ela não será apagada: será marcada como CANCELADA, deixa de contar como saldo a receber e os pagamentos continuam no histórico.\n\nCancelar a venda {v.Id}?",
                "Cancelar venda", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (resposta != DialogResult.Yes) return;
            _db.CancelarVenda(v.Id);
        }
        else
        {
            if (MessageBox.Show($"Excluir a venda {v.Id} ({v.Produto}) e suas parcelas? Ela ainda não tem pagamentos registrados.",
                    "Confirmar exclusão", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _db.DeleteVenda(v.Id);
        }
        if (_vendaEmEdicao == v.Id) LimparVendaForm();
        RefreshVendas(); RefreshClientes(); RefreshDashboard(); RefreshAvisos(); RefreshPagamentosFiltro(); RefreshRelatorios(); RefreshExcelMirror();
    }

    // ---------- Pagamentos ----------
    private Panel MontarPagamentos()
    {
        var page = new Panel { BackColor = Color.FromArgb(246, 247, 242) };
        var top = Topo(250);
        AddRow(top, 0, "Venda (com saldo):", _comboVendaPag, 520);
        AddRow(top, 1, "Data do pagamento:", _dtPagData);
        AddRow(top, 2, "Valor pago (R$) *:", _numPagValor);
        var formasPanel = new FlowLayoutPanel { Height = 34, BackColor = Color.White };
        foreach (var (emoji, nomeForma) in new[] { ("💵", "Dinheiro"), ("📱", "Pix"), ("💳", "Cartão"), ("🧾", "Boleto"), ("•", "Outro") })
        {
            var rb = new RadioButton
            {
                Appearance = Appearance.Button, Text = $"{emoji} {nomeForma}", Tag = nomeForma,
                Width = 112, Height = 30, TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(2),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), BackColor = Color.White, ForeColor = Color.FromArgb(71, 85, 105)
            };
            rb.CheckedChanged += (_, _) =>
            {
                foreach (var b in _formaPagBotoes)
                {
                    b.BackColor = b.Checked ? Color.FromArgb(220, 252, 231) : Color.White;
                    b.ForeColor = b.Checked ? Color.FromArgb(20, 83, 45) : Color.FromArgb(71, 85, 105);
                }
            };
            if (_formaPagBotoes.Count == 1) { rb.Checked = true; rb.BackColor = Color.FromArgb(220, 252, 231); rb.ForeColor = Color.FromArgb(20, 83, 45); }
            _formaPagBotoes.Add(rb);
            formasPanel.Controls.Add(rb);
        }
        AddRow(top, 3, "Forma:", formasPanel, 560);
        AddRow(top, 4, "Observação:", _txtPagObs);

        var filtro = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(8) };
        filtro.Controls.Add(new Label { Text = "Histórico de:", AutoSize = true });
        filtro.Controls.Add(_dtPagDe); filtro.Controls.Add(new Label { Text = "até", AutoSize = true }); filtro.Controls.Add(_dtPagAte);
        filtro.Controls.Add(Btn("Filtrar histórico", RefreshPagamentosFiltro));

        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Registrar pagamento", RegistrarPagamento));
        botoes.Controls.Add(Btn("Enviar confirmação no WhatsApp (wa.me)", EnviarConfirmacaoPagamento));
        page.Controls.Add(_gridPagamentos);
        page.Controls.Add(botoes);
        page.Controls.Add(filtro);
        page.Controls.Add(top);
        _gridPagamentos.CellPainting += GridPagamentos_CellPainting;
        page.Controls.Add(Cabecalho("Pagamentos", "Registre e acompanhe os recebimentos", out _));
        return page;
    }

    private string FormaPagamentoSelecionada() =>
        _formaPagBotoes.FirstOrDefault(r => r.Checked)?.Tag?.ToString() ?? "Pix";

    private void GridPagamentos_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        var grid = (DataGridView)sender;
        var col = grid.Columns[e.ColumnIndex].Name;
        if (col != "Forma" && col != "Status") return;
        var selecionada = grid.Rows[e.RowIndex].Selected;
        var fundo = selecionada ? Color.FromArgb(187, 247, 208) : (e.RowIndex % 2 == 0 ? Color.White : Color.FromArgb(240, 253, 244));
        using (var bg = new SolidBrush(fundo)) e.Graphics.FillRectangle(bg, e.CellBounds);
        var valor = grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value?.ToString() ?? "";
        var (corFundo, corTexto, texto) = col == "Status"
            ? (valor == "Confirmado" ? (Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52), valor) : (Color.FromArgb(254, 243, 199), Color.FromArgb(146, 64, 14), valor))
            : valor switch
            {
                "Dinheiro" => (Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52), "💵 Dinheiro"),
                "Pix" => (Color.FromArgb(204, 251, 241), Color.FromArgb(17, 94, 89), "📱 Pix"),
                "Cartão" => (Color.FromArgb(224, 231, 255), Color.FromArgb(55, 48, 163), "💳 Cartão"),
                "Boleto" => (Color.FromArgb(255, 237, 213), Color.FromArgb(154, 52, 18), "🧾 Boleto"),
                _ => (Color.FromArgb(243, 244, 246), Color.FromArgb(55, 65, 81), valor)
            };
        var rect = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 3, Math.Max(10, e.CellBounds.Width - 16), e.CellBounds.Height - 6);
        using var path = RoundedRectPath(rect, 8);
        using var pincel = new SolidBrush(corFundo);
        e.Graphics.FillPath(pincel, path);
        TextRenderer.DrawText(e.Graphics, texto, new Font("Segoe UI", 8.5f, FontStyle.Bold), rect, corTexto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.Handled = true;
    }

    private void RefreshPagamentosFiltro()
    {
        _gridPagamentos.DataSource = _db.ListPagamentos(_dtPagDe.Value.Date, _dtPagAte.Value.Date);
        Esconder(_gridPagamentos, "Id", "ClienteId", "ConfirmadoEm");
        Renomear(_gridPagamentos, ("DataPagamento", "Data"), ("ClienteNome", "Cliente"), ("VendaId", "Venda"),
            ("Valor", "Valor"), ("Forma", "Forma"), ("Status", "Confirmação"), ("Observacao", "Observação"));
    }

    private void SelecionarPagamentoNaGrid(int pagamentoId)
    {
        foreach (DataGridViewRow row in _gridPagamentos.Rows)
        {
            if (row.DataBoundItem is not Pagamento p || p.Id != pagamentoId) continue;
            foreach (DataGridViewCell celula in row.Cells)
            {
                if (!celula.Visible) continue;
                _gridPagamentos.CurrentCell = celula;
                break;
            }
            row.Selected = true;
            return;
        }
    }

    private void RegistrarPagamento()
    {
        if (_comboVendaPag.SelectedItem is not ComboItem item) throw new ArgumentException("Selecione uma venda com saldo.");
        var dataPag = _dtPagData.Value.Date;
        _ultimoPagamentoId = _db.RegistrarPagamento(item.Id, dataPag, _numPagValor.Value, FormaPagamentoSelecionada(), _txtPagObs.Text);
        // Garante que o pagamento recém-registrado apareça no histórico filtrado e fique selecionado.
        if (dataPag < _dtPagDe.Value.Date) _dtPagDe.Value = dataPag;
        if (dataPag > _dtPagAte.Value.Date) _dtPagAte.Value = dataPag;
        RefreshVendas(); RefreshClientes(); RefreshDashboard(); RefreshAvisos(); RefreshPagamentosFiltro(); RefreshRelatorios(); RefreshExcelMirror();
        SelecionarPagamentoNaGrid(_ultimoPagamentoId);
        var venda = _vendasParaCombo.FirstOrDefault(v => v.Id == item.Id);
        MessageBox.Show($"Pagamento registrado. Saldo atual da venda: {_db.SaldoVenda(item.Id).ToString("C2", new System.Globalization.CultureInfo("pt-BR"))}" + (venda != null ? $"\nCliente: {venda.ClienteNome}" : ""),
            "Controle de Vendas");
    }

    private void EnviarConfirmacaoPagamento()
    {
        var pag = _gridPagamentos.CurrentRow?.DataBoundItem as Pagamento;
        if (pag == null && _ultimoPagamentoId > 0) pag = _db.GetPagamento(_ultimoPagamentoId);
        if (pag == null) throw new ArgumentException("Selecione um pagamento no histórico ou registre um pagamento primeiro.");
        var cliente = _db.GetCliente(pag.ClienteId) ?? throw new ArgumentException("Cliente não encontrado.");
        var venda = _db.ListVendas().FirstOrDefault(v => v.Id == pag.VendaId) ?? throw new ArgumentException("Venda não encontrada.");
        var templates = _db.GetTemplates();
        var texto = templates.GetValueOrDefault("confirmacao_pagamento",
            "Olá {nome}! Recebi seu pagamento de R$ {valorPagamento}. Saldo atual: R$ {saldo}. Obrigado!");
        var msg = WhatsAppHelper.MontarConfirmacao(texto, cliente, venda, pag);
        var url = WhatsAppHelper.Url(cliente, msg);
        _db.LogAviso(cliente.Id, null, "confirmacao_pagamento", msg);
        _db.MarcarPagamentoConfirmado(pag.Id);
        WhatsAppHelper.Abrir(url);
        RefreshPagamentosFiltro();
        RefreshRelatorios();
    }

    // ---------- Avisos / WhatsApp ----------
    private Panel MontarAvisos()
    {
        var page = new Panel { BackColor = Color.FromArgb(246, 247, 242) };
        var top = Topo(110);
        top.Controls.Add(new Label { Text = "Filtrar parcelas pendentes:", Left = 10, Top = 10, AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(20, 83, 45) });
        foreach (var (rad, x, w) in new[] { (_radTodos, 10, 170), (_radVencidos, 190, 170), (_radProximos, 370, 240) })
        {
            rad.Appearance = Appearance.Button;
            rad.Left = x; rad.Top = 32; rad.Width = w; rad.Height = 32;
            rad.TextAlign = ContentAlignment.MiddleCenter;
            top.Controls.Add(rad);
        }
        _radTodos.CheckedChanged += (_, _) => RefreshAvisos();
        _radVencidos.CheckedChanged += (_, _) => RefreshAvisos();
        _radProximos.CheckedChanged += (_, _) => RefreshAvisos();
        top.Controls.Add(new Label
        {
            Text = "Marque as parcelas e use “Abrir WhatsApp dos selecionados” — abre o wa.me com a mensagem pronta para você conferir e enviar.",
            Left = 10, Top = 72, AutoSize = true
        });

        var splitAvisos = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 760 };
        splitAvisos.Panel1.Controls.Add(_gridAvisos);
        var painelPreview = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(10) };
        _lblPreviewMsg = new Label
        {
            Dock = DockStyle.Top, Height = 170, AutoSize = false, BackColor = Color.FromArgb(220, 252, 231),
            BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(10), Font = new Font("Segoe UI", 9.5f),
            Text = "Selecione uma parcela pendente para ver a prévia da mensagem aqui."
        };
        var rodapePreview = new Label { Dock = DockStyle.Bottom, Height = 26, Text = "✓✓ via wa.me — envio manual, você confere e clica em Enviar.", Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(100, 116, 139) };
        painelPreview.Controls.Add(_lblPreviewMsg);
        painelPreview.Controls.Add(rodapePreview);
        painelPreview.Controls.Add(new Label { Text = "💬 Pré-visualização da mensagem", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = Color.FromArgb(20, 83, 45) });
        splitAvisos.Panel2.Controls.Add(painelPreview);
        splitAvisos.HandleCreated += (_, _) => splitAvisos.BeginInvoke(new Action(() =>
        {
            try { splitAvisos.SplitterDistance = Math.Max(260, splitAvisos.Width * 62 / 100); } catch { }
        }));

        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Abrir WhatsApp do cliente selecionado", EnviarAvisoSelecionado));
        botoes.Controls.Add(Btn("Abrir WhatsApp dos selecionados", EnviarAvisosSelecionados));
        botoes.Controls.Add(Btn("Atualizar lista", RefreshAvisos));
        page.Controls.Add(splitAvisos);
        page.Controls.Add(botoes);
        page.Controls.Add(top);
        _gridAvisos.CellDoubleClick += (_, _) => EnviarAvisoSelecionado();
        _gridAvisos.SelectionChanged += (_, _) => AtualizarPreviewAviso();
        if (!_gridAvisos.Columns.Contains("Selecionado"))
        {
            _gridAvisos.Columns.Insert(0, new DataGridViewCheckBoxColumn
            {
                Name = "Selecionado", DataPropertyName = "Selecionado", HeaderText = "",
                Width = 36, AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            });
        }
        page.Controls.Add(Cabecalho("Avisos / WhatsApp", "Mensagens prontas — você só confere e clica em enviar", out _));
        return page;
    }

    private void AtualizarPreviewAviso()
    {
        var p = _gridAvisos.CurrentRow?.DataBoundItem as ParcelaPendente;
        if (p == null)
        {
            _lblPreviewMsg.Text = "Selecione uma parcela pendente para ver a prévia da mensagem aqui.";
            return;
        }
        var cliente = _db.GetCliente(p.ClienteId);
        if (cliente != null) p.SaldoCliente = cliente.SaldoDevedor;
        var tipo = WhatsAppHelper.TipoTemplatePara(p);
        var texto = _db.GetTemplates().GetValueOrDefault(tipo, "Olá {nome}! Parcela {numero} de R$ {valorParcela} com vencimento em {vencimento}. Saldo: R$ {saldo}.");
        _lblPreviewMsg.Text = WhatsAppHelper.MontarMensagem(texto, p);
    }

    private void EnviarAviso(ParcelaPendente p)
    {
        var cliente = _db.GetCliente(p.ClienteId);
        if (cliente != null) p.SaldoCliente = cliente.SaldoDevedor;
        var tipo = WhatsAppHelper.TipoTemplatePara(p);
        var texto = _db.GetTemplates().GetValueOrDefault(tipo, "Olá {nome}! Parcela {numero} de R$ {valorParcela} com vencimento em {vencimento}. Saldo: R$ {saldo}.");
        var msg = WhatsAppHelper.MontarMensagem(texto, p);
        var url = WhatsAppHelper.Url(p, msg);
        _db.LogAviso(p.ClienteId, p.ParcelaId, tipo, msg);
        WhatsAppHelper.Abrir(url);
    }

    private void EnviarAvisosSelecionados()
    {
        var selecionadas = new List<ParcelaPendente>();
        foreach (DataGridViewRow row in _gridAvisos.Rows)
        {
            if (row.DataBoundItem is ParcelaPendente p && p.Selecionado) selecionadas.Add(p);
        }
        if (selecionadas.Count == 0)
        {
            EnviarAvisoSelecionado();
            return;
        }
        if (selecionadas.Count > 1 && MessageBox.Show($"Abrir o WhatsApp para {selecionadas.Count} clientes selecionados?", "Confirmar", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        foreach (var p in selecionadas) EnviarAviso(p);
        RefreshRelatorios();
        RefreshAvisos();
    }
    private void RefreshAvisos()
    {
        var pend = _db.ListParcelasPendentes();
        var hoje = DateTime.Today;
        var vencidasCount = pend.Count(p => p.Vencimento.Date < hoje);
        var proximasCount = pend.Count(p => p.Vencimento.Date >= hoje && p.Vencimento.Date <= hoje.AddDays(_db.DiasAlerta));
        _radTodos.Text = $"Todos ({pend.Count})";
        _radVencidos.Text = $"Só vencidos ({vencidasCount})";
        _radProximos.Text = $"Próximos do vencimento ({proximasCount})";
        IEnumerable<ParcelaPendente> filtrado = pend;
        if (_radVencidos.Checked) filtrado = pend.Where(p => p.Vencimento.Date < hoje);
        else if (_radProximos.Checked) filtrado = pend.Where(p => p.Vencimento.Date >= hoje && p.Vencimento.Date <= hoje.AddDays(_db.DiasAlerta));
        _gridAvisos.DataSource = filtrado.ToList();
        Esconder(_gridAvisos, "ParcelaId", "VendaId", "ClienteId", "ValorPago");
        Renomear(_gridAvisos, ("ClienteNome", "Cliente"), ("Telefone", "WhatsApp"), ("Produto", "Produto"),
            ("Numero", "Parcela"), ("Vencimento", "Vencimento"), ("Valor", "Valor"), ("SaldoParcela", "Saldo parcela"),
            ("SaldoCliente", "Saldo cliente"), ("Status", "Status"), ("Selecionado", ""));
        AtualizarPreviewAviso();
    }

    private void EnviarAvisoSelecionado()
    {
        var p = _gridAvisos.CurrentRow?.DataBoundItem as ParcelaPendente
            ?? throw new ArgumentException("Selecione uma parcela pendente na lista.");
        EnviarAviso(p);
        RefreshRelatorios();
    }

    // ---------- Relatórios ----------
    private Panel MontarRelatorios()
    {
        var page = new Panel { BackColor = Color.FromArgb(246, 247, 242) };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(8) };
        top.Controls.Add(new Label { Text = "Período:", AutoSize = true });
        top.Controls.Add(_dtRelDe); top.Controls.Add(new Label { Text = "até", AutoSize = true }); top.Controls.Add(_dtRelAte);
        top.Controls.Add(Btn("Atualizar relatórios", RefreshRelatorios));
        top.Controls.Add(Btn("Exportar relatório em Excel", ExportarRelatorioExcel));
        top.Controls.Add(Btn("Fazer backup agora", () =>
        {
            var destino = _db.BackupNow(_db.GetConfig("pasta_backup"));
            MessageBox.Show($"Backup salvo em:\n{destino}", "Backup");
        }));

        var kpiPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(4, 8, 4, 4) };
        foreach (var (lblValor, titulo, corValor) in new[]
                 {
                     (_lblRelSaldoTotal, "💰 SALDO DEVEDOR TOTAL", Color.FromArgb(11, 43, 33)),
                     (_lblRelRecebido, "✅ RECEBIDO NO PERÍODO", Color.FromArgb(22, 163, 74)),
                     (_lblRelAvisos, "💬 AVISOS ENVIADOS", Color.FromArgb(11, 43, 33))
                 })
        {
            var box = new Panel { Width = 300, Height = 82, BackColor = Color.White, Margin = new Padding(4) };
            Arredondar(box);
            box.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(226, 232, 240));
                using var path = RoundedPath(box.Width - 1, box.Height - 1, 12);
                e.Graphics.DrawPath(pen, path);
            };
            box.Controls.Add(new Label { Text = titulo, Left = 12, Top = 10, AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
            lblValor.Left = 12; lblValor.Top = 34; lblValor.AutoSize = true; lblValor.Font = new Font("Segoe UI", 17f, FontStyle.Bold); lblValor.ForeColor = corValor;
            box.Controls.Add(lblValor);
            kpiPanel.Controls.Add(box);
        }

        var secChart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        _chartRecebimentos = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        _chartRecebimentos.Paint += ChartRecebimentos_Paint;
        secChart.Controls.Add(_chartRecebimentos);
        secChart.Controls.Add(new Label
        {
            Text = "📈 Recebimentos por semana", Dock = DockStyle.Top, Height = 26, AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.FromArgb(220, 252, 231),
            ForeColor = Color.FromArgb(20, 83, 45), Font = new Font("Segoe UI", 10f, FontStyle.Bold), Padding = new Padding(6, 0, 0, 0)
        });

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 300 };
        var split2 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 560 };
        split2.Panel1.Controls.Add(secChart);
        split2.Panel2.Controls.Add(Secao("👥 Clientes com saldo devedor", _gridRelSaldos));
        var split2b = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 560 };
        split2b.Panel1.Controls.Add(Secao("💵 Pagamentos recebidos no período", _gridRelPag));
        split2b.Panel2.Controls.Add(Secao("💬 Histórico de avisos de WhatsApp no período", _gridRelAvisos));
        split.Panel1.Controls.Add(split2);
        split.Panel2.Controls.Add(split2b);
        split2.HandleCreated += (_, _) => split2.BeginInvoke(new Action(() =>
        {
            try { split2.SplitterDistance = Math.Max(200, split2.Width * 50 / 100); } catch { }
        }));
        split2b.HandleCreated += (_, _) => split2b.BeginInvoke(new Action(() =>
        {
            try { split2b.SplitterDistance = Math.Max(200, split2b.Width * 50 / 100); } catch { }
        }));
        split.HandleCreated += (_, _) => split.BeginInvoke(new Action(() =>
        {
            try { split.SplitterDistance = Math.Max(150, split.Height * 50 / 100); } catch { }
        }));
        _gridRelPag.CellPainting += GridPagamentos_CellPainting;
        page.Controls.Add(split);
        page.Controls.Add(kpiPanel);
        page.Controls.Add(top);
        page.Controls.Add(Cabecalho("Relatórios", "Acompanhe saldos, recebimentos e avisos enviados", out _));
        return page;
    }

    private void ChartRecebimentos_Paint(object sender, PaintEventArgs e)
    {
        var painel = (Panel)sender;
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (_semanasRecebimentos.Count == 0) return;
        var max = _semanasRecebimentos.Max();
        if (max <= 0) max = 1;
        var area = new Rectangle(36, 36, Math.Max(10, painel.Width - 72), Math.Max(10, painel.Height - 76));
        using var pen = new Pen(Color.FromArgb(203, 213, 225));
        g.DrawLine(pen, area.Left, area.Bottom, area.Right, area.Bottom);
        var slot = area.Width / 4.0;
        var larguraBarra = Math.Min(58, slot * 0.55);
        for (var i = 0; i < 4; i++)
        {
            var valor = _semanasRecebimentos[i];
            var altura = (double)(valor / max) * area.Height;
            if (altura < 2 && valor > 0) altura = 2;
            var x = (int)(area.Left + slot * i + (slot - larguraBarra) / 2);
            var y = area.Bottom - (int)altura;
            using (var pincel = new SolidBrush(Color.FromArgb(22, 163, 74)))
                g.FillRectangle(pincel, x, y, (int)larguraBarra, (int)altura);
            TextRenderer.DrawText(g, valor.ToString("C0"), new Font("Segoe UI", 8.5f, FontStyle.Bold),
                new Rectangle(x - 24, y - 18, (int)larguraBarra + 48, 16), Color.FromArgb(20, 83, 45),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, $"Sem {i + 1}", new Font("Segoe UI", 8.5f),
                new Rectangle(x - 10, area.Bottom + 4, (int)larguraBarra + 20, 16), Color.FromArgb(100, 116, 139),
                TextFormatFlags.HorizontalCenter);
        }
    }

    private void RefreshRelatorios()
    {
        var clientesSaldo = _db.ListClientes("").Where(c => c.SaldoDevedor > 0.001m).OrderByDescending(c => c.SaldoDevedor).ToList();
        _gridRelSaldos.DataSource = clientesSaldo;
        Esconder(_gridRelSaldos, "Id", "Endereco", "Email", "Observacao", "Status");
        var pagamentosPeriodo = _db.ListPagamentos(_dtRelDe.Value.Date, _dtRelAte.Value.Date);
        _gridRelPag.DataSource = pagamentosPeriodo;
        Esconder(_gridRelPag, "Id", "ClienteId", "VendaId", "Observacao", "ConfirmadoEm");
        Renomear(_gridRelPag, ("Status", "Confirmação"), ("DataPagamento", "Data"), ("ClienteNome", "Cliente"), ("Valor", "Valor"), ("Forma", "Forma"));
        var avisosPeriodo = _db.ListAvisos(_dtRelDe.Value.Date, _dtRelAte.Value.Date);
        _gridRelAvisos.DataSource = avisosPeriodo;
        Esconder(_gridRelAvisos, "Id", "ClienteId", "ParcelaId");
        Renomear(_gridRelAvisos, ("ClienteNome", "Cliente"), ("Tipo", "Tipo"), ("CriadoEm", "Data"));

        _lblRelSaldoTotal.Text = clientesSaldo.Sum(c => c.SaldoDevedor).ToString("C2");
        _lblRelRecebido.Text = pagamentosPeriodo.Sum(x => x.Valor).ToString("C2");
        _lblRelAvisos.Text = avisosPeriodo.Count.ToString();

        _semanasRecebimentos.Clear();
        var inicio = _dtRelDe.Value.Date;
        var fim = _dtRelAte.Value.Date;
        var totalDias = Math.Max(1, (fim - inicio).Days + 1);
        var cursor = inicio;
        for (var i = 0; i < 4; i++)
        {
            var fimBalde = i == 3 ? fim : inicio.AddDays(Math.Max(1, totalDias * (i + 1) / 4) - 1);
            if (fimBalde < cursor) fimBalde = cursor;
            _semanasRecebimentos.Add(pagamentosPeriodo.Where(x => x.DataPagamento.Date >= cursor && x.DataPagamento.Date <= fimBalde).Sum(x => x.Valor));
            cursor = fimBalde.AddDays(1);
        }
        _chartRecebimentos.Invalidate();
    }
    private void ExportarRelatorioExcel()
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"relatorio-{_dtRelDe.Value:yyyyMMdd}-{_dtRelAte.Value:yyyyMMdd}.xlsx"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        ExcelMirror.ExportarRelatorio(_db, dlg.FileName, _dtRelDe.Value.Date, _dtRelAte.Value.Date);
        MessageBox.Show($"Relatório exportado para:\n{dlg.FileName}", "Relatórios");
    }

    // ---------- Configurações ----------
    private Panel MontarConfig()
    {
        var page = new Panel { BackColor = Color.FromArgb(246, 247, 242) };

        var topoCards = new TableLayoutPanel { Dock = DockStyle.Top, Height = 272, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 4, 0, 8) };
        topoCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        topoCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var cardSync = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(10), Margin = new Padding(0, 0, 6, 0) };
        var camposSync = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        AddRow(camposSync, 0, "Planilha Excel (OneDrive):", _txtExcelPath, 240);
        AddRow(camposSync, 1, "Pasta de backup:", _txtBackupPath, 240);
        camposSync.Controls.Add(new Label { Text = "💡 Aponte a planilha para uma pasta sincronizada pelo OneDrive.", Left = 185, Top = 80, Width = 290, Height = 34, ForeColor = Color.FromArgb(146, 64, 14), Font = new Font("Segoe UI", 8.5f) });
        var botoesSync = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(2, 8, 2, 8), BackColor = Color.White };
        botoesSync.Controls.Add(Btn("Regenerar Excel agora", () => { RefreshExcelMirror(); MessageBox.Show("Planilha regenerada.", "Excel"); }));
        botoesSync.Controls.Add(Btn("Restaurar backup", RestaurarBackup));
        cardSync.Controls.Add(camposSync);
        cardSync.Controls.Add(botoesSync);
        cardSync.Controls.Add(new Label { Text = "☁️ Sincronização e backup", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Color.FromArgb(11, 43, 33) });
        topoCards.Controls.Add(cardSync, 0, 0);

        var cardAlertas = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(10), Margin = new Padding(6, 0, 0, 0) };
        var camposAlertas = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        _chkAlertas.CheckedChanged += (_, _) => AtualizarToggleAlertas();
        AddRow(camposAlertas, 0, "Alertas de vencimento:", _chkAlertas, 220);
        camposAlertas.Controls.Add(new Label { Text = "Desligado = só alertas do dia", Left = 185, Top = 44, Width = 300, AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(100, 116, 139) });
        AddRow(camposAlertas, 2, "Alertar dias antes:", _numDiasAlerta, 140);
        camposAlertas.Controls.Add(new Label { Text = "Avisa o cliente com antecedência", Left = 185, Top = 112, Width = 300, AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(100, 116, 139) });
        AddRow(camposAlertas, 4, "Alertar saldo acima de (R$):", _numValorAlerta, 160);
        camposAlertas.Controls.Add(new Label { Text = "Destaca clientes de maior risco", Left = 185, Top = 180, Width = 300, AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(100, 116, 139) });
        cardAlertas.Controls.Add(camposAlertas);
        cardAlertas.Controls.Add(new Label { Text = "🔔 Alertas", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Color.FromArgb(11, 43, 33) });
        topoCards.Controls.Add(cardAlertas, 1, 0);

        var mid = new Panel { Dock = DockStyle.Top, Height = 312, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(10) };
        var headerModelo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, BackColor = Color.White, Padding = new Padding(2, 6, 2, 2) };
        headerModelo.Controls.Add(new Label { Text = "Modelo de mensagem (WhatsApp):", AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = Color.FromArgb(20, 83, 45), Margin = new Padding(0, 6, 10, 0) });
        headerModelo.Controls.Add(_comboTemplate);
        var chips = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, BackColor = Color.White, Padding = new Padding(2) };
        foreach (var variavel in new[] { "{nome}", "{produto}", "{numero}", "{valorParcela}", "{vencimento}", "{saldo}", "{valorPagamento}", "{dataPagamento}" })
        {
            var nomeVar = variavel;
            var chip = new Button
            {
                Text = nomeVar, AutoSize = true, FlatStyle = FlatStyle.Flat, Margin = new Padding(2),
                Padding = new Padding(6, 3, 6, 3), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(240, 253, 244), ForeColor = Color.FromArgb(20, 83, 45)
            };
            chip.FlatAppearance.BorderColor = Color.FromArgb(134, 239, 172);
            chip.Click += (_, _) =>
            {
                _txtTemplate.Focus();
                var pos = _txtTemplate.SelectionStart;
                _txtTemplate.SelectedText = nomeVar;
                _txtTemplate.SelectionStart = pos + nomeVar.Length;
            };
            chips.Controls.Add(chip);
        }
        _txtTemplate.Dock = DockStyle.Fill;
        _txtTemplate.Font = new Font("Segoe UI", 9.5f);
        mid.Controls.Add(_txtTemplate);
        mid.Controls.Add(chips);
        mid.Controls.Add(headerModelo);
        _comboTemplate.SelectedIndexChanged += (_, _) => CarregarTemplateSelecionado();

        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Salvar configurações + modelo", SalvarConfig));

        page.Controls.Add(mid);
        page.Controls.Add(topoCards);
        page.Controls.Add(botoes);
        page.Controls.Add(Cabecalho("Configurações", "Sincronização, alertas e modelos de mensagem", out _));
        return page;
    }

    private void AtualizarToggleAlertas()
    {
        _chkAlertas.Text = _chkAlertas.Checked ? "🔔 Alertas ativados" : "🔕 Alertas desligados";
        _chkAlertas.BackColor = _chkAlertas.Checked ? Color.FromArgb(220, 252, 231) : Color.White;
        _chkAlertas.ForeColor = _chkAlertas.Checked ? Color.FromArgb(20, 83, 45) : Color.FromArgb(100, 116, 139);
    }
    private void CarregarConfigNosCampos()
    {
        _txtExcelPath.Text = _db.GetConfig("caminho_excel");
        _txtBackupPath.Text = _db.GetConfig("pasta_backup");
        if (int.TryParse(_db.GetConfig("dias_alerta", "3"), out var d)) _numDiasAlerta.Value = Math.Clamp(d, 0, 365);
        if (decimal.TryParse(_db.GetConfig("valor_alerta_saldo", "1000"), out var v)) _numValorAlerta.Value = Math.Clamp(v, 0, 999999999m);
        _chkAlertas.Checked = _db.GetConfig("alertas_ativos", "1") != "0";
        AtualizarToggleAlertas();
        CarregarTemplateSelecionado();
    }

    private void CarregarTemplateSelecionado()
    {
        var tipo = _comboTemplate.Text;
        _txtTemplate.Text = _db.GetTemplates().GetValueOrDefault(tipo, "");
    }

    private void SalvarConfig()
    {
        _db.SetConfig("caminho_excel", _txtExcelPath.Text.Trim());
        _db.SetConfig("pasta_backup", _txtBackupPath.Text.Trim());
        _db.SetConfig("alertas_ativos", _chkAlertas.Checked ? "1" : "0");
        _db.SetConfig("dias_alerta", ((int)_numDiasAlerta.Value).ToString());
        _db.SetConfig("valor_alerta_saldo", _numValorAlerta.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _db.SaveTemplate(_comboTemplate.Text, _txtTemplate.Text.Trim());
        RefreshDashboard(); RefreshAvisos(); RefreshExcelMirror();
        MessageBox.Show("Configurações salvas.", "Controle de Vendas");
    }

    private void RestaurarBackup()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Escolher backup para restaurar",
            Filter = "Backups do Controle de Vendas (*.db)|*.db|Todos os arquivos (*.*)|*.*"
        };
        var pasta = _db.GetConfig("pasta_backup");
        if (Directory.Exists(pasta)) dlg.InitialDirectory = pasta;
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var resposta = MessageBox.Show(
            "Restaurar este backup?\n\nOs dados atuais serão substituídos pelos dados do arquivo escolhido. Antes disso, o app salva automaticamente uma cópia de segurança do estado atual.\n\n" + dlg.FileName,
            "Restaurar backup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (resposta != DialogResult.Yes) return;
        var seguranca = _db.RestoreBackup(dlg.FileName);
        CarregarConfigNosCampos();
        RefreshAll();
        RefreshExcelMirror();
        MessageBox.Show($"Backup restaurado com sucesso.\n\nCópia de segurança do estado anterior salva em:\n{seguranca}", "Restaurar backup");
    }
}
