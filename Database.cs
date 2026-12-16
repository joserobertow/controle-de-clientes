using Microsoft.Data.Sqlite;

namespace CrediFacil;

public class DashboardInfo
{
    public decimal TotalAReceber { get; set; }
    public decimal TotalVencido { get; set; }
    public decimal TotalProximos { get; set; }
    public decimal RecebidoMes { get; set; }
    public int ClientesInadimplentes { get; set; }
    public int ParcelasVencidas { get; set; }
}

public class Database
{
    private readonly string _path;
    public string DbPath => _path;

    public Database(string path = null)
    {
        _path = path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CrediFacil", "credifacil.db");
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        Initialize();
    }

    private SqliteConnection Open()
    {
        var c = new SqliteConnection($"Data Source={_path};Foreign Keys=True");
        c.Open();
        return c;
    }

    private static void Exec(SqliteConnection c, string sql, Action<SqliteCommand> bind = null)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        bind?.Invoke(cmd);
        cmd.ExecuteNonQuery();
    }

    private static long ScalarLong(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        var v = cmd.ExecuteScalar();
        return v == null || v == DBNull.Value ? 0 : Convert.ToInt64(v);
    }

    public void Initialize()
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        var schema = @"
CREATE TABLE IF NOT EXISTS config (
  chave TEXT PRIMARY KEY, valor TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS clientes (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  nome TEXT NOT NULL, telefone TEXT NOT NULL,
  endereco TEXT DEFAULT '', email TEXT DEFAULT '', observacao TEXT DEFAULT '',
  criado_em TEXT NOT NULL DEFAULT (datetime('now','localtime')));
CREATE TABLE IF NOT EXISTS vendas (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  cliente_id INTEGER NOT NULL REFERENCES clientes(id),
  produto TEXT NOT NULL, valor_total REAL NOT NULL, entrada REAL NOT NULL DEFAULT 0,
  data_venda TEXT NOT NULL, forma_pagamento TEXT NOT NULL DEFAULT 'Fiado',
  num_parcelas INTEGER NOT NULL DEFAULT 1, primeira_vencimento TEXT NOT NULL,
  intervalo_dias INTEGER NOT NULL DEFAULT 30, observacao TEXT DEFAULT '',
  criado_em TEXT NOT NULL DEFAULT (datetime('now','localtime')));
CREATE TABLE IF NOT EXISTS parcelas (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  venda_id INTEGER NOT NULL REFERENCES vendas(id) ON DELETE CASCADE,
  numero INTEGER NOT NULL, vencimento TEXT NOT NULL,
  valor REAL NOT NULL, valor_pago REAL NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS pagamentos (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  venda_id INTEGER NOT NULL REFERENCES vendas(id) ON DELETE CASCADE,
  cliente_id INTEGER NOT NULL REFERENCES clientes(id),
  data_pagamento TEXT NOT NULL, valor REAL NOT NULL,
  forma TEXT NOT NULL DEFAULT 'Dinheiro', observacao TEXT DEFAULT '',
  criado_em TEXT NOT NULL DEFAULT (datetime('now','localtime')));
CREATE TABLE IF NOT EXISTS pagamento_alocacoes (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  pagamento_id INTEGER NOT NULL REFERENCES pagamentos(id) ON DELETE CASCADE,
  parcela_id INTEGER NOT NULL REFERENCES parcelas(id) ON DELETE CASCADE,
  valor REAL NOT NULL);
CREATE TABLE IF NOT EXISTS templates (
  tipo TEXT PRIMARY KEY, texto TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS registro_avisos (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  cliente_id INTEGER REFERENCES clientes(id),
  parcela_id INTEGER REFERENCES parcelas(id),
  tipo TEXT NOT NULL, canal TEXT NOT NULL DEFAULT 'wa.me',
  mensagem TEXT NOT NULL, criado_em TEXT NOT NULL DEFAULT (datetime('now','localtime')));
CREATE INDEX IF NOT EXISTS idx_parcelas_venda ON parcelas(venda_id);
CREATE INDEX IF NOT EXISTS idx_parcelas_venc ON parcelas(vencimento);
CREATE INDEX IF NOT EXISTS idx_pagamentos_data ON pagamentos(data_pagamento);
";
        foreach (var stmt in schema.Split(';'))
        {
            var s = stmt.Trim();
            if (s.Length == 0) continue;
            Exec(c, s);
        }

        void SeedConfig(string k, string v)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO config(chave,valor) VALUES($k,$v)";
            cmd.Parameters.AddWithValue("$k", k);
            cmd.Parameters.AddWithValue("$v", v);
            cmd.ExecuteNonQuery();
        }
        var docs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CrediFacil");
        var oneDrive = Environment.GetEnvironmentVariable("OneDrive");
        var excelDefault = !string.IsNullOrWhiteSpace(oneDrive)
            ? Path.Combine(oneDrive, "CrediFacil", "credifacil.xlsx")
            : Path.Combine(docs, "credifacil.xlsx");
        SeedConfig("alertas_ativos", "1");
        SeedConfig("dias_alerta", "3");
        SeedConfig("valor_alerta_saldo", "1000");
        SeedConfig("caminho_excel", excelDefault);
        SeedConfig("pasta_backup", Path.Combine(docs, "backups"));
        SeedConfig("ultimo_backup_dia", "");

        var templates = new Dictionary<string, string>
        {
            ["antes_vencimento"] = "Olá {nome}! Passando para lembrar que a parcela {numero} ({produto}) no valor de R$ {valorParcela} vence em {vencimento}. Seu saldo devedor atual é R$ {saldo}. Obrigado!",
            ["dia_vencimento"] = "Olá {nome}! Sua parcela {numero} ({produto}) de R$ {valorParcela} vence hoje, dia {vencimento}. Seu saldo devedor atual é R$ {saldo}. Por favor, quando pagar me avise. Obrigado!",
            ["vencido"] = "Olá {nome}! Consta uma parcela vencida em {vencimento} ({produto}), valor R$ {valorParcela}. Seu saldo devedor atual é R$ {saldo}. Pode me chamar para regularizar? Obrigado!",
            ["confirmacao_pagamento"] = "Olá {nome}! Recebi seu pagamento de R$ {valorPagamento} em {dataPagamento} ({produto}). Seu saldo devedor atualizado é R$ {saldo}. Obrigado pela preferência!"
        };
        foreach (var kv in templates)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO templates(tipo,texto) VALUES($t,$x)";
            cmd.Parameters.AddWithValue("$t", kv.Key);
            cmd.Parameters.AddWithValue("$x", kv.Value);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    // ---------- Config ----------
    public string GetConfig(string chave, string padrao = "")
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT valor FROM config WHERE chave=$k";
        cmd.Parameters.AddWithValue("$k", chave);
        var v = cmd.ExecuteScalar();
        return v == null || v == DBNull.Value ? padrao : Convert.ToString(v) ?? padrao;
    }

    public void SetConfig(string chave, string valor)
    {
        using var c = Open();
        Exec(c, "INSERT INTO config(chave,valor) VALUES($k,$v) ON CONFLICT(chave) DO UPDATE SET valor=$v",
            cmd => { cmd.Parameters.AddWithValue("$k", chave); cmd.Parameters.AddWithValue("$v", valor); });
    }

    public int DiasAlerta => GetConfig("alertas_ativos", "1") == "0" ? 0 : int.TryParse(GetConfig("dias_alerta", "3"), out var d) ? d : 3;

    // ---------- Clientes ----------
    public List<Cliente> ListClientes(string busca = "")
    {
        var list = new List<Cliente>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT cl.id, cl.nome, cl.telefone, cl.endereco, cl.email, cl.observacao,
  COALESCE((SELECT SUM(p.valor - p.valor_pago) FROM parcelas p JOIN vendas v ON v.id=p.venda_id WHERE v.cliente_id=cl.id AND p.valor_pago < p.valor),0) AS saldo
FROM clientes cl
WHERE ($b='' OR cl.nome LIKE '%'||$b||'%' OR cl.telefone LIKE '%'||$b||'%')
ORDER BY cl.nome";
        cmd.Parameters.AddWithValue("$b", busca.Trim());
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                list.Add(new Cliente
                {
                    Id = r.GetInt32(0), Nome = r.GetString(1),
                    Telefone = r.GetString(2), Endereco = r.GetString(3), Email = r.GetString(4),
                    Observacao = r.GetString(5), SaldoDevedor = Convert.ToDecimal(r.GetDouble(6))
                });
            }
        }
        foreach (var cl in list) cl.Status = StatusDoCliente(c, cl);
        return list;
    }

    public int SaveCliente(Cliente cl)
    {
        using var c = Open();
        if (cl.Id <= 0)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO clientes(nome,telefone,endereco,email,observacao) VALUES($n,$t,$e,$em,$o); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$n", cl.Nome.Trim());
            cmd.Parameters.AddWithValue("$t", cl.Telefone.Trim()); cmd.Parameters.AddWithValue("$e", cl.Endereco.Trim());
            cmd.Parameters.AddWithValue("$em", cl.Email.Trim()); cmd.Parameters.AddWithValue("$o", cl.Observacao.Trim());
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
        Exec(c, "UPDATE clientes SET nome=$n,telefone=$t,endereco=$e,email=$em,observacao=$o WHERE id=$id",
            cmd =>
            {
                cmd.Parameters.AddWithValue("$n", cl.Nome.Trim());
                cmd.Parameters.AddWithValue("$t", cl.Telefone.Trim()); cmd.Parameters.AddWithValue("$e", cl.Endereco.Trim());
                cmd.Parameters.AddWithValue("$em", cl.Email.Trim()); cmd.Parameters.AddWithValue("$o", cl.Observacao.Trim());
                cmd.Parameters.AddWithValue("$id", cl.Id);
            });
        return cl.Id;
    }

    public void DeleteCliente(int id)
    {
        using var c = Open();
        if (ScalarLong(c, $"SELECT COUNT(*) FROM vendas WHERE cliente_id={id}") > 0)
            throw new InvalidOperationException("Este cliente tem vendas. Não é possível excluir; edite os dados dele.");
        Exec(c, "DELETE FROM registro_avisos WHERE cliente_id=$id; DELETE FROM clientes WHERE id=$id",
            cmd => cmd.Parameters.AddWithValue("$id", id));
    }

    private string StatusDoCliente(SqliteConnection c, Cliente cl)
    {
        if (cl.SaldoDevedor <= 0.001m) return "Quitado";
        var hoje = DateTime.Today;
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT
  (SELECT COUNT(*) FROM parcelas p JOIN vendas v ON v.id=p.venda_id WHERE v.cliente_id=$id AND p.valor_pago<p.valor AND p.vencimento<$hoje),
  (SELECT MIN(p.vencimento) FROM parcelas p JOIN vendas v ON v.id=p.venda_id WHERE v.cliente_id=$id AND p.valor_pago<p.valor)";
        cmd.Parameters.AddWithValue("$id", cl.Id);
        cmd.Parameters.AddWithValue("$hoje", hoje.ToString("yyyy-MM-dd"));
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return "Em dia";
        var vencidas = r.GetInt32(0);
        if (vencidas > 0) return "Atrasado";
        var proximo = r.IsDBNull(1) ? (DateTime?)null : DateTime.Parse(r.GetString(1));
        if (proximo.HasValue && proximo.Value.Date <= hoje.AddDays(DiasAlerta)) return "Vence em breve";
        return "Em dia";
    }

    public Cliente GetCliente(int id)
    {
        return ListClientes("").FirstOrDefault(x => x.Id == id);
    }

    // ---------- Vendas / Parcelas ----------
    public int SaveVenda(Venda v)
    {
        if (v.ValorTotal <= 0) throw new ArgumentException("Informe um valor total maior que zero.");
        if (v.Entrada < 0 || v.Entrada > v.ValorTotal) throw new ArgumentException("A entrada não pode ser maior que o valor total.");
        var financiado = v.ValorTotal - v.Entrada;
        var n = financiado <= 0 ? 0 : Math.Max(1, v.NumParcelas);
        using var c = Open();
        using var tx = c.BeginTransaction();
        long vendaId;
        if (v.Id <= 0)
        {
            using var cmd = c.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO vendas(cliente_id,produto,valor_total,entrada,data_venda,forma_pagamento,num_parcelas,primeira_vencimento,intervalo_dias,observacao)
VALUES($cid,$p,$vt,$en,$d,$fp,$np,$pv,$iv,$o); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$cid", v.ClienteId); cmd.Parameters.AddWithValue("$p", v.Produto.Trim());
            cmd.Parameters.AddWithValue("$vt", (double)v.ValorTotal); cmd.Parameters.AddWithValue("$en", (double)v.Entrada);
            cmd.Parameters.AddWithValue("$d", v.DataVenda.ToString("yyyy-MM-dd")); cmd.Parameters.AddWithValue("$fp", v.FormaPagamento);
            cmd.Parameters.AddWithValue("$np", n); cmd.Parameters.AddWithValue("$pv", v.PrimeiraVencimento.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$iv", Math.Max(1, v.IntervaloDias)); cmd.Parameters.AddWithValue("$o", v.Observacao.Trim());
            vendaId = Convert.ToInt64(cmd.ExecuteScalar());
        }
        else
        {
            vendaId = v.Id;
            throw new InvalidOperationException("Edição de venda com parcelas já geradas não é suportada no MVP: exclua e lance novamente para evitar divergência de parcelas/pagamentos.");
        }

        if (n > 0)
        {
            var baseVal = Math.Round(financiado / n, 2);
            for (var i = 1; i <= n; i++)
            {
                var valor = i == n ? financiado - baseVal * (n - 1) : baseVal;
                // Parcelas mensais: sempre no mesmo dia do 1º vencimento (AddMonths limita ao último dia do mês quando necessário).
                var venc = v.PrimeiraVencimento.Date.AddMonths(i - 1);
                using var cmd = c.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO parcelas(venda_id,numero,vencimento,valor) VALUES($v,$n,$d,$x)";
                cmd.Parameters.AddWithValue("$v", vendaId); cmd.Parameters.AddWithValue("$n", i);
                cmd.Parameters.AddWithValue("$d", venc.ToString("yyyy-MM-dd")); cmd.Parameters.AddWithValue("$x", (double)valor);
                cmd.ExecuteNonQuery();
            }
        }
        tx.Commit();
        return (int)vendaId;
    }

    public List<Venda> ListVendas()
    {
        var list = new List<Venda>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT v.id,v.cliente_id,cl.nome,v.produto,v.valor_total,v.entrada,v.data_venda,v.forma_pagamento,
       v.num_parcelas,v.primeira_vencimento,v.intervalo_dias,v.observacao,
       COALESCE((SELECT SUM(p.valor_pago) FROM parcelas p WHERE p.venda_id=v.id),0) AS pago
FROM vendas v JOIN clientes cl ON cl.id=v.cliente_id ORDER BY v.data_venda DESC, v.id DESC";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Venda
            {
                Id = r.GetInt32(0), ClienteId = r.GetInt32(1), ClienteNome = r.GetString(2), Produto = r.GetString(3),
                ValorTotal = Convert.ToDecimal(r.GetDouble(4)), Entrada = Convert.ToDecimal(r.GetDouble(5)),
                DataVenda = DateTime.Parse(r.GetString(6)), FormaPagamento = r.GetString(7), NumParcelas = r.GetInt32(8),
                PrimeiraVencimento = DateTime.Parse(r.GetString(9)), IntervaloDias = r.GetInt32(10), Observacao = r.GetString(11),
                ValorPago = Convert.ToDecimal(r.GetDouble(12))
            });
        }
        return list;
    }

    public void DeleteVenda(int id)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        void Run(string sql)
        {
            using var cmd = c.CreateCommand(); cmd.Transaction = tx; cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("$id", id); cmd.ExecuteNonQuery();
        }
        Run("DELETE FROM pagamento_alocacoes WHERE pagamento_id IN (SELECT id FROM pagamentos WHERE venda_id=$id)");
        Run("DELETE FROM pagamentos WHERE venda_id=$id");
        Run("DELETE FROM registro_avisos WHERE parcela_id IN (SELECT id FROM parcelas WHERE venda_id=$id)");
        Run("DELETE FROM parcelas WHERE venda_id=$id");
        Run("DELETE FROM vendas WHERE id=$id");
        tx.Commit();
    }

    public decimal SaldoVenda(int vendaId)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(valor-valor_pago),0) FROM parcelas WHERE venda_id=$id";
        cmd.Parameters.AddWithValue("$id", vendaId);
        var v = cmd.ExecuteScalar();
        return v == null || v == DBNull.Value ? 0m : Convert.ToDecimal(Convert.ToDouble(v));
    }

    public List<ParcelaPendente> ListParcelasPendentes()
    {
        var list = new List<ParcelaPendente>();
        var hoje = DateTime.Today;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT p.id,p.venda_id,p.numero,p.vencimento,p.valor,p.valor_pago,
       cl.id,cl.nome,cl.telefone,v.produto,
       COALESCE((SELECT SUM(pp.valor-pp.valor_pago) FROM parcelas pp JOIN vendas vv ON vv.id=pp.venda_id WHERE vv.cliente_id=cl.id AND pp.valor_pago<pp.valor),0) AS saldo_cliente
FROM parcelas p
JOIN vendas v ON v.id=p.venda_id
JOIN clientes cl ON cl.id=v.cliente_id
WHERE p.valor_pago < p.valor - 0.001
ORDER BY p.vencimento ASC, p.id ASC";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var venc = DateTime.Parse(r.GetString(3));
            var valorPago = Convert.ToDecimal(r.GetDouble(5));
            var valor = Convert.ToDecimal(r.GetDouble(4));
            string status;
            if (venc.Date < hoje) status = "Vencida";
            else if (venc.Date == hoje) status = "Vence hoje";
            else if (venc.Date <= hoje.AddDays(DiasAlerta)) status = "Próxima";
            else status = "Aberta";
            if (valorPago > 0) status += " (parcial)";
            list.Add(new ParcelaPendente
            {
                ParcelaId = r.GetInt32(0), VendaId = r.GetInt32(1), Numero = r.GetInt32(2), Vencimento = venc,
                Valor = valor, ValorPago = valorPago,
                ClienteId = r.GetInt32(6), ClienteNome = r.GetString(7), Telefone = r.GetString(8), Produto = r.GetString(9),
                SaldoCliente = Convert.ToDecimal(r.GetDouble(10)), Status = status
            });
        }
        return list;
    }

    public List<ParcelaPendente> ListTodasParcelas()
    {
        var list = new List<ParcelaPendente>();
        var hoje = DateTime.Today;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT p.id,p.venda_id,p.numero,p.vencimento,p.valor,p.valor_pago,
       cl.id,cl.nome,cl.telefone,v.produto,
       COALESCE((SELECT SUM(pp.valor-pp.valor_pago) FROM parcelas pp JOIN vendas vv ON vv.id=pp.venda_id WHERE vv.cliente_id=cl.id AND pp.valor_pago<pp.valor),0) AS saldo_cliente
FROM parcelas p
JOIN vendas v ON v.id=p.venda_id
JOIN clientes cl ON cl.id=v.cliente_id
ORDER BY p.vencimento ASC, p.id ASC";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var venc = DateTime.Parse(r.GetString(3));
            var valor = Convert.ToDecimal(r.GetDouble(4));
            var valorPago = Convert.ToDecimal(r.GetDouble(5));
            string status;
            if (valorPago >= valor - 0.001m) status = "Paga";
            else if (venc.Date < hoje) status = "Vencida";
            else if (venc.Date == hoje) status = "Vence hoje";
            else if (venc.Date <= hoje.AddDays(DiasAlerta)) status = "Próxima";
            else status = "Aberta";
            if (valorPago > 0 && valorPago < valor - 0.001m) status += " (parcial)";
            list.Add(new ParcelaPendente
            {
                ParcelaId = r.GetInt32(0), VendaId = r.GetInt32(1), Numero = r.GetInt32(2), Vencimento = venc,
                Valor = valor, ValorPago = valorPago,
                ClienteId = r.GetInt32(6), ClienteNome = r.GetString(7), Telefone = r.GetString(8), Produto = r.GetString(9),
                SaldoCliente = Convert.ToDecimal(r.GetDouble(10)), Status = status
            });
        }
        return list;
    }

    // ---------- Pagamentos ----------
    public int RegistrarPagamento(int vendaId, DateTime data, decimal valor, string forma, string observacao)
    {
        if (valor <= 0) throw new ArgumentException("Informe um valor de pagamento maior que zero.");
        using var c = Open();
        using var tx = c.BeginTransaction();

        int clienteId;
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx; cmd.CommandText = "SELECT cliente_id FROM vendas WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", vendaId);
            var v = cmd.ExecuteScalar() ?? throw new InvalidOperationException("Venda não encontrada.");
            clienteId = Convert.ToInt32(v);
        }
        var saldo = SaldoVendaNoTx(c, tx, vendaId);
        if (valor > saldo + 0.001m)
            throw new InvalidOperationException($"O pagamento ({valor:C}) é maior que o saldo devedor da venda ({saldo:C}).");

        long pagId;
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO pagamentos(venda_id,cliente_id,data_pagamento,valor,forma,observacao) VALUES($v,$c,$d,$x,$f,$o); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$v", vendaId); cmd.Parameters.AddWithValue("$c", clienteId);
            cmd.Parameters.AddWithValue("$d", data.ToString("yyyy-MM-dd")); cmd.Parameters.AddWithValue("$x", (double)valor);
            cmd.Parameters.AddWithValue("$f", forma); cmd.Parameters.AddWithValue("$o", observacao.Trim());
            pagId = Convert.ToInt64(cmd.ExecuteScalar());
        }

        var restantes = new List<(int Id, decimal Saldo)>();
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT id,valor-valor_pago FROM parcelas WHERE venda_id=$v AND valor_pago < valor-0.001 ORDER BY vencimento,id";
            cmd.Parameters.AddWithValue("$v", vendaId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) restantes.Add((r.GetInt32(0), Convert.ToDecimal(r.GetDouble(1))));
        }
        var falta = valor;
        foreach (var (parcelaId, saldoParcela) in restantes)
        {
            if (falta <= 0) break;
            var aplicar = Math.Min(saldoParcela, falta);
            using (var cmd = c.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO pagamento_alocacoes(pagamento_id,parcela_id,valor) VALUES($p,$par,$x)";
                cmd.Parameters.AddWithValue("$p", pagId); cmd.Parameters.AddWithValue("$par", parcelaId); cmd.Parameters.AddWithValue("$x", (double)aplicar);
                cmd.ExecuteNonQuery();
            }
            using (var cmd = c.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "UPDATE parcelas SET valor_pago=valor_pago+$x WHERE id=$par";
                cmd.Parameters.AddWithValue("$x", (double)aplicar); cmd.Parameters.AddWithValue("$par", parcelaId);
                cmd.ExecuteNonQuery();
            }
            falta -= aplicar;
        }
        tx.Commit();
        return (int)pagId;
    }

    private static decimal SaldoVendaNoTx(SqliteConnection c, SqliteTransaction tx, int vendaId)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT COALESCE(SUM(valor-valor_pago),0) FROM parcelas WHERE venda_id=$id";
        cmd.Parameters.AddWithValue("$id", vendaId);
        var v = cmd.ExecuteScalar();
        return v == null || v == DBNull.Value ? 0m : Convert.ToDecimal(Convert.ToDouble(v));
    }

    public List<Pagamento> ListPagamentos(DateTime de, DateTime ate)
    {
        var list = new List<Pagamento>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT pg.id,pg.venda_id,pg.cliente_id,cl.nome,pg.data_pagamento,pg.valor,pg.forma,pg.observacao,
  CASE WHEN EXISTS (SELECT 1 FROM registro_avisos ra WHERE ra.cliente_id=pg.cliente_id AND ra.tipo='confirmacao_pagamento' AND date(ra.criado_em)>=pg.data_pagamento) THEN 'Confirmado' ELSE 'Aviso pendente' END AS status
FROM pagamentos pg JOIN clientes cl ON cl.id=pg.cliente_id
WHERE pg.data_pagamento BETWEEN $de AND $at ORDER BY pg.data_pagamento DESC, pg.id DESC";
        cmd.Parameters.AddWithValue("$de", de.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$at", ate.ToString("yyyy-MM-dd"));
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Pagamento
            {
                Id = r.GetInt32(0), VendaId = r.GetInt32(1), ClienteId = r.GetInt32(2), ClienteNome = r.GetString(3),
                DataPagamento = DateTime.Parse(r.GetString(4)), Valor = Convert.ToDecimal(r.GetDouble(5)),
                Forma = r.GetString(6), Observacao = r.GetString(7), Status = r.GetString(8)
            });
        }
        return list;
    }

    public Pagamento GetPagamento(int id) =>
        ListPagamentos(DateTime.MinValue, DateTime.MaxValue).FirstOrDefault(p => p.Id == id);

    // ---------- Dashboard / Templates / Avisos ----------
    public DashboardInfo GetDashboard()
    {
        var pend = ListParcelasPendentes();
        var hoje = DateTime.Today;
        var mes = new DateTime(hoje.Year, hoje.Month, 1);
        var recebidos = ListPagamentos(mes, mes.AddMonths(1).AddDays(-1));
        var vencidas = pend.Where(p => p.Vencimento.Date < hoje).ToList();
        return new DashboardInfo
        {
            TotalAReceber = pend.Sum(p => p.SaldoParcela),
            TotalVencido = vencidas.Sum(p => p.SaldoParcela),
            TotalProximos = pend.Where(p => p.Vencimento.Date >= hoje && p.Vencimento.Date <= hoje.AddDays(DiasAlerta)).Sum(p => p.SaldoParcela),
            RecebidoMes = recebidos.Sum(p => p.Valor),
            ClientesInadimplentes = vencidas.Select(p => p.ClienteId).Distinct().Count(),
            ParcelasVencidas = vencidas.Count
        };
    }

    public Dictionary<string, string> GetTemplates()
    {
        var d = new Dictionary<string, string>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT tipo,texto FROM templates";
        using var r = cmd.ExecuteReader();
        while (r.Read()) d[r.GetString(0)] = r.GetString(1);
        return d;
    }

    public void SaveTemplate(string tipo, string texto)
    {
        using var c = Open();
        Exec(c, "INSERT INTO templates(tipo,texto) VALUES($t,$x) ON CONFLICT(tipo) DO UPDATE SET texto=$x",
            cmd => { cmd.Parameters.AddWithValue("$t", tipo); cmd.Parameters.AddWithValue("$x", texto); });
    }

    public void LogAviso(int clienteId, int? parcelaId, string tipo, string mensagem)
    {
        using var c = Open();
        Exec(c, "INSERT INTO registro_avisos(cliente_id,parcela_id,tipo,canal,mensagem) VALUES($c,$p,$t,'wa.me',$m)",
            cmd =>
            {
                cmd.Parameters.AddWithValue("$c", clienteId);
                cmd.Parameters.AddWithValue("$p", parcelaId.HasValue ? (object)parcelaId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("$t", tipo); cmd.Parameters.AddWithValue("$m", mensagem);
            });
    }

    public List<RegistroAviso> ListAvisos(DateTime de, DateTime ate)
    {
        var list = new List<RegistroAviso>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT ra.id, ra.cliente_id, COALESCE(cl.nome,''), ra.parcela_id, ra.tipo, ra.canal, ra.mensagem, ra.criado_em
FROM registro_avisos ra LEFT JOIN clientes cl ON cl.id=ra.cliente_id
WHERE date(ra.criado_em) BETWEEN $de AND $at ORDER BY ra.id DESC";
        cmd.Parameters.AddWithValue("$de", de.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$at", ate.ToString("yyyy-MM-dd"));
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new RegistroAviso
            {
                Id = r.GetInt32(0), ClienteId = r.GetInt32(1), ClienteNome = r.GetString(2),
                ParcelaId = r.IsDBNull(3) ? null : r.GetInt32(3), Tipo = r.GetString(4), Canal = r.GetString(5),
                Mensagem = r.GetString(6), CriadoEm = DateTime.Parse(r.GetString(7))
            });
        }
        return list;
    }

    // ---------- Backup ----------
    public string BackupNow(string pasta)
    {
        Directory.CreateDirectory(pasta);
        var dest = Path.Combine(pasta, $"credifacil-backup-{DateTime.Now:yyyyMMdd-HHmmss}.db");
        File.Copy(_path, dest, overwrite: true);
        foreach (var old in new DirectoryInfo(pasta).GetFiles("credifacil-backup-*.db").OrderByDescending(f => f.LastWriteTime).Skip(30))
        {
            try { old.Delete(); } catch { /* mantém o backup atual */ }
        }
        SetConfig("ultimo_backup_dia", DateTime.Today.ToString("yyyy-MM-dd"));
        return dest;
    }

    public void BackupSeNecessario()
    {
        var pasta = GetConfig("pasta_backup");
        if (string.IsNullOrWhiteSpace(pasta)) return;
        if (GetConfig("ultimo_backup_dia") != DateTime.Today.ToString("yyyy-MM-dd"))
        {
            try { BackupNow(pasta); } catch { /* não bloqueia a abertura do app */ }
        }
    }
}
