namespace CrediFacil;

public class MainForm : Form
{
    private readonly Database _db;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 60 * 60 * 1000 };

    // Dashboard
    private readonly Label _lblReceber = new();
    private readonly Label _lblVencido = new();
    private readonly Label _lblProximos = new();
    private readonly Label _lblRecebidoMes = new();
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

    // Pagamentos
    private readonly ComboBox _comboVendaPag = new();
    private readonly DateTimePicker _dtPagData = Dt();
    private readonly NumericUpDown _numPagValor = Num(999999999m);
    private readonly ComboBox _comboPagForma = Cmb("Dinheiro", "Pix", "Cartão", "Boleto", "Outro");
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

    public MainForm(Database db)
    {
        _db = db;
        Text = "Controle de Clientes";
        try
        {
            using var iconeStream = typeof(MainForm).Assembly.GetManifestResourceStream("CrediFacil.app.ico");
            if (iconeStream != null) Icon = new Icon(iconeStream);
        }
        catch { /* mantém o ícone padrão do executável */ }
        Width = 1220; Height = 780;
        MinimumSize = new Size(980, 620);
        BackColor = Color.FromArgb(242, 247, 243);
        Font = new Font("Segoe UI", 9.5f);
        _dtRelDe.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _dtPagDe.Value = _dtRelDe.Value;

        var tabs = new TabControl { Dock = DockStyle.Fill, DrawMode = TabDrawMode.OwnerDrawFixed, ItemSize = new Size(168, 34) };
        tabs.DrawItem += (_, e) =>
        {
            var pagina = tabs.TabPages[e.Index];
            var selecionada = e.Index == tabs.SelectedIndex;
            using var fundo = new SolidBrush(selecionada ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 252, 231));
            e.Graphics.FillRectangle(fundo, e.Bounds);
            using var borda = new Pen(selecionada ? Color.FromArgb(20, 83, 45) : Color.FromArgb(134, 239, 172));
            e.Graphics.DrawRectangle(borda, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
            using var fonte = new Font("Segoe UI", 10f, selecionada ? FontStyle.Bold : FontStyle.Regular);
            using var pincel = new SolidBrush(selecionada ? Color.White : Color.FromArgb(20, 83, 45));
            var textoCompleto = pagina.Text ?? "";
            var idxEspaco = textoCompleto.IndexOf(' ');
            var icone = idxEspaco > 0 ? textoCompleto[..idxEspaco] : "";
            var texto = idxEspaco > 0 ? textoCompleto[(idxEspaco + 1)..] : textoCompleto;
            var formato = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
            using var fonteIcone = new Font("Segoe UI Emoji", 10f);
            var larguraIcone = string.IsNullOrEmpty(icone) ? 0 : e.Graphics.MeasureString(icone + " ", fonteIcone).Width;
            var larguraTexto = e.Graphics.MeasureString(texto, fonte, 10000, formato).Width;
            var larguraTotal = larguraIcone + larguraTexto;
            var xInicial = e.Bounds.X + Math.Max(0, (e.Bounds.Width - larguraTotal) / 2);
            var rectIcone = new RectangleF(xInicial, e.Bounds.Y, larguraIcone, e.Bounds.Height);
            var rectTexto = new RectangleF(xInicial + larguraIcone, e.Bounds.Y, larguraTexto + 4, e.Bounds.Height);
            if (!string.IsNullOrEmpty(icone))
                e.Graphics.DrawString(icone, fonteIcone, pincel, rectIcone, formato);
            e.Graphics.DrawString(texto, fonte, pincel, rectTexto, formato);
        };
        tabs.TabPages.Add(MontarDashboard());
        tabs.TabPages.Add(MontarClientes());
        tabs.TabPages.Add(MontarVendas());
        tabs.TabPages.Add(MontarPagamentos());
        tabs.TabPages.Add(MontarAvisos());
        tabs.TabPages.Add(MontarRelatorios());
        tabs.TabPages.Add(MontarConfig());
        Controls.Add(tabs);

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
    private TabPage MontarDashboard()
    {
        var page = new TabPage("🏠 Dashboard");
        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 110, Padding = new Padding(10) };
        var coresCards = new[]
        {
            Color.FromArgb(22, 163, 74), Color.FromArgb(220, 38, 38),
            Color.FromArgb(217, 119, 6), Color.FromArgb(13, 148, 136)
        };
        var indiceCard = 0;
        foreach (var (lbl, titulo) in new[]
                 {
                     (_lblReceber, "💰 Total a receber"), (_lblVencido, "🚨 Total vencido"),
                     (_lblProximos, "⏰ Próximos vencimentos"), (_lblRecebidoMes, "✅ Recebido no mês")
                 })
        {
            var cor = coresCards[indiceCard++];
            var box = new Panel { Width = 250, Height = 80, BorderStyle = BorderStyle.FixedSingle, BackColor = cor, Margin = new Padding(4) };
            box.Controls.Add(new Label { Text = titulo, Left = 10, Top = 8, AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 10f, FontStyle.Bold) });
            lbl.Left = 10; lbl.Top = 34; lbl.AutoSize = true; lbl.Font = new Font("Segoe UI", 16f, FontStyle.Bold); lbl.ForeColor = Color.White;
            box.Controls.Add(lbl);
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
        Esconder(_gridProx, "ParcelaId", "VendaId", "ClienteId", "SaldoCliente", "Status");
        Renomear(_gridProx, ("ClienteNome", "Cliente"), ("Produto", "Produto"), ("Numero", "Nº"),
            ("Vencimento", "Vencimento"), ("SaldoParcela", "Saldo da parcela"));
    }

    // ---------- Clientes ----------
    private TabPage MontarClientes()
    {
        var page = new TabPage("👥 Clientes");
        var top = Topo(250);
        AddRow(top, 0, "Buscar (nome/telefone):", _txtBuscaCliente, 420);
        _txtBuscaCliente.TextChanged += (_, _) => RefreshClientes();
        AddRow(top, 1, "Nome completo *:", _txtCNome);
        AddRow(top, 2, "Telefone / WhatsApp *:", _txtCTelefone);
        AddRow(top, 3, "Endereço:", _txtCEndereco);
        AddRow(top, 4, "E-mail:", _txtCEmail);
        AddRow(top, 5, "Observação:", _txtCObs);
        top.Controls.Add(new Label { Text = "Uso: preencha e clique em Salvar. Clique numa linha para editar.", Left = 10, Top = 215, AutoSize = true });

        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Novo / Limpar", LimparCliente));
        botoes.Controls.Add(Btn("Salvar cliente", SalvarCliente));
        botoes.Controls.Add(Btn("Excluir cliente", ExcluirCliente));
        page.Controls.Add(_gridClientes);
        page.Controls.Add(botoes);
        page.Controls.Add(top);
        _gridClientes.CellDoubleClick += (_, _) => CarregarClienteSelecionado();
        _gridClientes.SelectionChanged += (_, _) => CarregarClienteSelecionado();
        return page;
    }

    private void RefreshClientes()
    {
        _gridClientes.DataSource = _db.ListClientes(_txtBuscaCliente.Text);
        Esconder(_gridClientes, "Id", "Endereco", "Email", "Observacao");
        Renomear(_gridClientes, ("Nome", "Nome"), ("Telefone", "WhatsApp"), ("SaldoDevedor", "Saldo devedor"));
        foreach (DataGridViewColumn c in _gridClientes.Columns)
            if (c.Name == "SaldoDevedor") c.DefaultCellStyle.Format = "\"R$\" #,##0.00";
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
        _clienteSel = _db.SaveCliente(new Cliente
        {
            Id = _clienteSel, Nome = _txtCNome.Text, Telefone = _txtCTelefone.Text,
            Endereco = _txtCEndereco.Text, Email = _txtCEmail.Text, Observacao = _txtCObs.Text
        });
        RefreshClientesCombo(); RefreshClientes(); RefreshDashboard(); RefreshExcelMirror();
        MessageBox.Show("Cliente salvo.", "CrediFacil");
    }

    private void ExcluirCliente()
    {
        var cl = ClienteSelecionado() ?? throw new ArgumentException("Selecione um cliente na lista.");
        if (MessageBox.Show($"Excluir {cl.Nome}?", "Confirmar", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        _db.DeleteCliente(cl.Id);
        LimparCliente(); RefreshClientesCombo(); RefreshClientes(); RefreshDashboard(); RefreshExcelMirror();
    }

    // ---------- Vendas ----------
    private TabPage MontarVendas()
    {
        var page = new TabPage("🧾 Vendas / Dívidas");
        var top = Topo(320);
        AddRow(top, 0, "Cliente *:", _comboClienteVenda);
        AddRow(top, 1, "Produto ou serviço *:", _txtProduto);
        AddRow(top, 2, "Valor total (R$) *:", _numValorTotal);
        AddRow(top, 3, "Entrada (R$):", _numEntrada);
        AddRow(top, 4, "Data da venda:", _dtVenda);
        AddRow(top, 5, "Forma combinada:", _comboFormaVenda);
        AddRow(top, 6, "Nº de parcelas:", _numParcelas, 140);
        AddRow(top, 7, "1º vencimento:", _dtPrimeira);
        top.Controls.Add(new Label { Text = "Ex.: 1º vencimento em 15/12 — as próximas parcelas vencem todo dia 15.", Left = 185, Top = 285, AutoSize = true });

        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Salvar venda e gerar parcelas", SalvarVenda));
        botoes.Controls.Add(Btn("Excluir venda selecionada", ExcluirVenda));
        botoes.Controls.Add(Btn("Ir para Pagamentos", () =>
        {
            var v = _gridVendas.CurrentRow?.DataBoundItem as Venda;
            if (v != null) _comboVendaPag.SelectedValue = v.Id;
            ((TabControl)Controls[0]).SelectedIndex = 3;
        }));
        page.Controls.Add(_gridVendas);
        page.Controls.Add(botoes);
        page.Controls.Add(top);
        return page;
    }

    private void RefreshVendas()
    {
        _vendasParaCombo = _db.ListVendas();
        _gridVendas.DataSource = _vendasParaCombo;
        Esconder(_gridVendas, "Id", "ClienteId", "ValorPago", "FormaPagamento", "NumParcelas", "PrimeiraVencimento", "IntervaloDias", "Observacao");
        Renomear(_gridVendas, ("ClienteNome", "Cliente"), ("Produto", "Produto/serviço"), ("ValorTotal", "Total"),
            ("Entrada", "Entrada"), ("DataVenda", "Data"), ("Saldo", "Saldo devedor"));
        foreach (var col in new[] { "ValorTotal", "Entrada", "Saldo" })
            if (_gridVendas.Columns.Contains(col)) _gridVendas.Columns[col].DefaultCellStyle.Format = "\"R$\" #,##0.00";

        var sel = _comboVendaPag.SelectedValue;
        _comboVendaPag.DataSource = null;
        _comboVendaPag.Items.Clear();
        foreach (var v in _vendasParaCombo.Where(x => x.Saldo > 0.001m))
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
        var id = _db.SaveVenda(new Venda
        {
            ClienteId = Convert.ToInt32(_comboClienteVenda.SelectedValue),
            Produto = _txtProduto.Text,
            ValorTotal = _numValorTotal.Value, Entrada = _numEntrada.Value,
            DataVenda = _dtVenda.Value, FormaPagamento = _comboFormaVenda.Text,
            NumParcelas = (int)_numParcelas.Value, PrimeiraVencimento = _dtPrimeira.Value,
            Observacao = _txtObsVenda.Text
        });
        RefreshVendas(); RefreshClientes(); RefreshDashboard(); RefreshAvisos(); RefreshExcelMirror();
        MessageBox.Show($"Venda {id} salva e parcelas geradas.", "CrediFacil");
    }

    private void ExcluirVenda()
    {
        var v = _gridVendas.CurrentRow?.DataBoundItem as Venda ?? throw new ArgumentException("Selecione uma venda na lista.");
        if (MessageBox.Show($"Excluir a venda {v.Id} ({v.Produto}) e seus pagamentos/parcelas?", "Confirmar", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        _db.DeleteVenda(v.Id);
        RefreshVendas(); RefreshClientes(); RefreshDashboard(); RefreshAvisos(); RefreshPagamentosFiltro(); RefreshExcelMirror();
    }

    // ---------- Pagamentos ----------
    private TabPage MontarPagamentos()
    {
        var page = new TabPage("💰 Pagamentos");
        var top = Topo(250);
        AddRow(top, 0, "Venda (com saldo):", _comboVendaPag, 520);
        AddRow(top, 1, "Data do pagamento:", _dtPagData);
        AddRow(top, 2, "Valor pago (R$) *:", _numPagValor);
        AddRow(top, 3, "Forma:", _comboPagForma);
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
        return page;
    }

    private void RefreshPagamentosFiltro()
    {
        _gridPagamentos.DataSource = _db.ListPagamentos(_dtPagDe.Value.Date, _dtPagAte.Value.Date);
        Esconder(_gridPagamentos, "Id", "ClienteId");
        Renomear(_gridPagamentos, ("DataPagamento", "Data"), ("ClienteNome", "Cliente"), ("VendaId", "Venda"),
            ("Valor", "Valor"), ("Forma", "Forma"), ("Observacao", "Observação"));
    }

    private void RegistrarPagamento()
    {
        if (_comboVendaPag.SelectedItem is not ComboItem item) throw new ArgumentException("Selecione uma venda com saldo.");
        _ultimoPagamentoId = _db.RegistrarPagamento(item.Id, _dtPagData.Value.Date, _numPagValor.Value, _comboPagForma.Text, _txtPagObs.Text);
        RefreshVendas(); RefreshClientes(); RefreshDashboard(); RefreshAvisos(); RefreshPagamentosFiltro(); RefreshRelatorios(); RefreshExcelMirror();
        var venda = _vendasParaCombo.FirstOrDefault(v => v.Id == item.Id);
        MessageBox.Show($"Pagamento registrado. Saldo atual da venda: {_db.SaldoVenda(item.Id):C2}" + (venda != null ? $"\nCliente: {venda.ClienteNome}" : ""),
            "CrediFacil");
    }

    private void EnviarConfirmacaoPagamento()
    {
        if (_ultimoPagamentoId <= 0) throw new ArgumentException("Registre um pagamento primeiro nesta sessão.");
        var pag = _db.GetPagamento(_ultimoPagamentoId) ?? throw new ArgumentException("Pagamento não encontrado.");
        var cliente = _db.GetCliente(pag.ClienteId) ?? throw new ArgumentException("Cliente não encontrado.");
        var venda = _db.ListVendas().First(v => v.Id == pag.VendaId);
        var templates = _db.GetTemplates();
        var texto = templates.GetValueOrDefault("confirmacao_pagamento",
            "Olá {nome}! Recebi seu pagamento de R$ {valorPagamento}. Saldo atual: R$ {saldo}. Obrigado!");
        var msg = WhatsAppHelper.MontarConfirmacao(texto, cliente, venda, pag);
        _db.LogAviso(cliente.Id, null, "confirmacao_pagamento", msg);
        WhatsAppHelper.Abrir(WhatsAppHelper.Url(cliente, msg));
        RefreshRelatorios();
    }

    // ---------- Avisos / WhatsApp ----------
    private TabPage MontarAvisos()
    {
        var page = new TabPage("💬 Avisos / WhatsApp");
        var top = Topo(110);
        top.Controls.Add(new Label { Text = "Filtrar parcelas pendentes:", Left = 10, Top = 10, AutoSize = true });
        _radTodos.Left = 10; _radTodos.Top = 35; top.Controls.Add(_radTodos);
        _radVencidos.Left = 170; _radVencidos.Top = 35; top.Controls.Add(_radVencidos);
        _radProximos.Left = 320; _radProximos.Top = 35; top.Controls.Add(_radProximos);
        _radTodos.CheckedChanged += (_, _) => RefreshAvisos();
        _radVencidos.CheckedChanged += (_, _) => RefreshAvisos();
        _radProximos.CheckedChanged += (_, _) => RefreshAvisos();
        top.Controls.Add(new Label
        {
            Text = "Clique em WhatsApp: abre o WhatsApp (wa.me) com a mensagem pronta — você só confere e clica em Enviar.",
            Left = 10, Top = 62, AutoSize = true
        });

        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Abrir WhatsApp do cliente selecionado", EnviarAvisoSelecionado));
        botoes.Controls.Add(Btn("Atualizar lista", RefreshAvisos));
        page.Controls.Add(_gridAvisos);
        page.Controls.Add(botoes);
        page.Controls.Add(top);
        _gridAvisos.CellDoubleClick += (_, _) => EnviarAvisoSelecionado();
        return page;
    }

    private void RefreshAvisos()
    {
        var pend = _db.ListParcelasPendentes();
        var hoje = DateTime.Today;
        IEnumerable<ParcelaPendente> filtrado = pend;
        if (_radVencidos.Checked) filtrado = pend.Where(p => p.Vencimento.Date < hoje);
        else if (_radProximos.Checked) filtrado = pend.Where(p => p.Vencimento.Date >= hoje && p.Vencimento.Date <= hoje.AddDays(_db.DiasAlerta));
        _gridAvisos.DataSource = filtrado.ToList();
        Esconder(_gridAvisos, "ParcelaId", "VendaId", "ClienteId", "ValorPago");
        Renomear(_gridAvisos, ("ClienteNome", "Cliente"), ("Telefone", "WhatsApp"), ("Produto", "Produto"),
            ("Numero", "Parcela"), ("Vencimento", "Vencimento"), ("Valor", "Valor"), ("SaldoParcela", "Saldo parcela"),
            ("SaldoCliente", "Saldo cliente"), ("Status", "Status"));
    }

    private void EnviarAvisoSelecionado()
    {
        var p = _gridAvisos.CurrentRow?.DataBoundItem as ParcelaPendente
            ?? throw new ArgumentException("Selecione uma parcela pendente na lista.");
        var cliente = _db.GetCliente(p.ClienteId);
        if (cliente != null) p.SaldoCliente = cliente.SaldoDevedor;
        var tipo = WhatsAppHelper.TipoTemplatePara(p);
        var templates = _db.GetTemplates();
        var texto = templates.GetValueOrDefault(tipo, "Olá {nome}! Parcela {numero} de R$ {valorParcela} com vencimento em {vencimento}. Saldo: R$ {saldo}.");
        var msg = WhatsAppHelper.MontarMensagem(texto, p);
        _db.LogAviso(p.ClienteId, p.ParcelaId, tipo, msg);
        WhatsAppHelper.Abrir(WhatsAppHelper.Url(p, msg));
        RefreshRelatorios();
    }

    // ---------- Relatórios ----------
    private TabPage MontarRelatorios()
    {
        var page = new TabPage("📊 Relatórios");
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

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 180 };
        var split2 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 560 };
        split2.Panel1.Controls.Add(Secao("👥 Clientes com saldo devedor", _gridRelSaldos));
        split2.Panel2.Controls.Add(Secao("💵 Pagamentos recebidos no período", _gridRelPag));
        split.Panel1.Controls.Add(split2);
        split.Panel2.Controls.Add(Secao("💬 Histórico de avisos de WhatsApp no período", _gridRelAvisos));
        split2.HandleCreated += (_, _) => split2.BeginInvoke(new Action(() =>
        {
            try { split2.SplitterDistance = Math.Max(200, split2.Width * 50 / 100); } catch { }
        }));
        split.HandleCreated += (_, _) => split.BeginInvoke(new Action(() =>
        {
            try { split.SplitterDistance = Math.Max(150, split.Height * 45 / 100); } catch { }
        }));
        page.Controls.Add(split);
        page.Controls.Add(top);
        return page;
    }

    private void RefreshRelatorios()
    {
        _gridRelSaldos.DataSource = _db.ListClientes("").Where(c => c.SaldoDevedor > 0.001m).OrderByDescending(c => c.SaldoDevedor).ToList();
        Esconder(_gridRelSaldos, "Id", "Endereco", "Email", "Observacao");
        _gridRelPag.DataSource = _db.ListPagamentos(_dtRelDe.Value.Date, _dtRelAte.Value.Date);
        Esconder(_gridRelPag, "Id", "ClienteId");
        _gridRelAvisos.DataSource = _db.ListAvisos(_dtRelDe.Value.Date, _dtRelAte.Value.Date);
        Esconder(_gridRelAvisos, "Id", "ClienteId", "ParcelaId");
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
    private TabPage MontarConfig()
    {
        var page = new TabPage("⚙️ Configurações");
        var top = Topo(210);
        AddRow(top, 0, "Planilha Excel (OneDrive):", _txtExcelPath, 520);
        AddRow(top, 1, "Pasta de backup:", _txtBackupPath, 520);
        AddRow(top, 2, "Alertar dias antes:", _numDiasAlerta, 140);
        AddRow(top, 3, "Alertar saldo acima de (R$):", _numValorAlerta, 140);
        top.Controls.Add(new Label { Text = "Dica: aponte a planilha para uma pasta sincronizada pelo OneDrive (ex.: OneDrive\\CrediFacil).", Left = 185, Top = 145, AutoSize = true });

        var mid = new Panel { Dock = DockStyle.Top, Height = 300, Padding = new Padding(8) };
        mid.Controls.Add(new Label { Text = "Modelo de mensagem (WhatsApp):", Left = 10, Top = 8, AutoSize = true });
        _comboTemplate.Left = 220; _comboTemplate.Top = 5; mid.Controls.Add(_comboTemplate);
        _txtTemplate.Left = 10; _txtTemplate.Top = 40; _txtTemplate.Width = 900; _txtTemplate.Height = 150;
        mid.Controls.Add(_txtTemplate);
        mid.Controls.Add(new Label
        {
            Text = "Variáveis: {nome} {produto} {numero} {valorParcela} {vencimento} {saldo} {valorPagamento} {dataPagamento}",
            Left = 10, Top = 198, AutoSize = true
        });
        _comboTemplate.SelectedIndexChanged += (_, _) => CarregarTemplateSelecionado();

        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(8) };
        botoes.Controls.Add(Btn("Salvar configurações + modelo", SalvarConfig));
        botoes.Controls.Add(Btn("Regenerar planilha Excel agora", () => { RefreshExcelMirror(); MessageBox.Show("Planilha regenerada.", "Excel"); }));

        page.Controls.Add(mid);
        page.Controls.Add(botoes);
        page.Controls.Add(top);
        return page;
    }

    private void CarregarConfigNosCampos()
    {
        _txtExcelPath.Text = _db.GetConfig("caminho_excel");
        _txtBackupPath.Text = _db.GetConfig("pasta_backup");
        if (int.TryParse(_db.GetConfig("dias_alerta", "3"), out var d)) _numDiasAlerta.Value = Math.Clamp(d, 0, 365);
        if (decimal.TryParse(_db.GetConfig("valor_alerta_saldo", "1000"), out var v)) _numValorAlerta.Value = Math.Clamp(v, 0, 999999999m);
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
        _db.SetConfig("dias_alerta", ((int)_numDiasAlerta.Value).ToString());
        _db.SetConfig("valor_alerta_saldo", _numValorAlerta.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _db.SaveTemplate(_comboTemplate.Text, _txtTemplate.Text.Trim());
        RefreshDashboard(); RefreshAvisos(); RefreshExcelMirror();
        MessageBox.Show("Configurações salvas.", "CrediFacil");
    }
}
