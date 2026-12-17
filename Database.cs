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
        // Pooling=False garante que o arquivo seja liberado ao fechar cada conexão (necessário para restaurar backup).
        var c = new SqliteConnection($"Data Source={_path};Foreign Keys=True;Default Timeout=5;Pooling=False");
        c.Open();
        return c;
    }

    private static bool ColunaExiste(SqliteConnection c, string tabela, string coluna)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({tabela})";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            if (string.Equals(r.GetString(1), coluna, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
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
        Exec(c, "PRAGMA journal_mode=WAL");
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
  status TEXT NOT NULL DEFAULT 'Ativa',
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
  confirmado_em TEXT,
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

        // Migrações para bancos criados em versões anteriores.
        if (!ColunaExiste(c, "vendas", "status"))
            Exec(c, "ALTER TABLE vendas ADD COLUMN status TEXT NOT NULL DEFAULT 'Ativa'");
        if (!ColunaExiste(c, "pagamentos", "confirmado_em"))
        {
            Exec(c, "ALTER TABLE pagamentos ADD COLUMN confirmado_em TEXT");
            // Converte o status que antes era deduzido do histórico de avisos (melhor esforço).
            Exec(c, @"
UPDATE pagamentos SET confirmado_em = (
    SELECT MIN(ra.criado_em) FROM registro_avisos ra
    WHERE ra.cliente_id = pagamentos.cliente_id
      AND ra.tipo = 'confirmacao_pagamento'
      AND date(ra.criado_em) >= pagamentos.data_pagamento
) WHERE confirmado_em IS NULL");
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
  COALESCE((SELECT SUM(p.valor - p.valor_pago) FROM parcelas p JOIN vendas v ON v.id=p.venda_id WHERE v.cliente_id=cl.id AND v.status <> 'Cancelada' AND p.valor_pago < p.valor),0) AS saldo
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
  (SELECT COUNT(*) FROM parcelas p JOIN vendas v ON v.id=p.venda_id WHERE v.cliente_id=$id AND v.status <> 'Cancelada' AND p.valor_pago<p.valor AND p.vencimento<$hoje),
  (SELECT MIN(p.vencimento) FROM parcelas p JOIN vendas v ON v.id=p.venda_id WHERE v.cliente_id=$id AND v.status <> 'Cancelada' AND p.valor_pago<p.valor)";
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
    private static void ValidarVenda(Venda v)
    {
        if (v.ClienteId <= 0) throw new ArgumentException("Selecione o cliente da venda.");
        if (string.IsNullOrWhiteSpace(v.Produto)) throw new ArgumentException("Informe o produto ou serviço vendido.");
        if (v.ValorTotal <= 0) throw new ArgumentException("Informe um valor total maior que zero.");
        if (v.Entrada < 0 || v.Entrada > v.ValorTotal) throw new ArgumentException("A entrada não pode ser maior que o valor total.");
        if (v.NumParcelas < 1) throw new ArgumentException("Informe pelo menos 1 parcela.");
    }

    private static void InserirParcelas(SqliteConnection c, SqliteTransaction tx, long vendaId, decimal financiado, int n, DateTime primeiraVencimento)
    {
        if (n <= 0) return;
        var baseVal = Math.Round(financiado / n, 2);
        for (var i = 1; i <= n; i++)
        {
            var valor = i == n ? financiado - baseVal * (n - 1) : baseVal;
            // Parcelas mensais: sempre no mesmo dia do 1º vencimento (AddMonths limita ao último dia do mês quando necessário).
            var venc = primeiraVencimento.Date.AddMonths(i - 1);
            using var cmd = c.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO parcelas(venda_id,numero,vencimento,valor) VALUES($v,$n,$d,$x)";
            cmd.Parameters.AddWithValue("$v", vendaId); cmd.Parameters.AddWithValue("$n", i);
            cmd.Parameters.AddWithValue("$d", venc.ToString("yyyy-MM-dd")); cmd.Parameters.AddWithValue("$x", (double)valor);
            cmd.ExecuteNonQuery();
        }
    }

    public int SaveVenda(Venda v)
    {
        if (v.Id > 0) throw new ArgumentException("Para alterar uma venda existente use AtualizarVenda.");
        ValidarVenda(v);
        var financiado = v.ValorTotal - v.Entrada;
        var n = financiado <= 0 ? 0 : Math.Max(1, v.NumParcelas);
        using var c = Open();
        using var tx = c.BeginTransaction();
        using (var checa = c.CreateCommand())
        {
            checa.Transaction = tx;
            checa.CommandText = "SELECT COUNT(*) FROM clientes WHERE id=$id";
            checa.Parameters.AddWithValue("$id", v.ClienteId);
            if (Convert.ToInt64(checa.ExecuteScalar()) == 0) throw new ArgumentException("Cliente não encontrado. Cadastre o cliente antes de lançar a venda.");
        }
        long vendaId;
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO vendas(cliente_id,produto,valor_total,entrada,data_venda,forma_pagamento,num_parcelas,primeira_vencimento,intervalo_dias,observacao,status)
VALUES($cid,$p,$vt,$en,$d,$fp,$np,$pv,$iv,$o,'Ativa'); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$cid", v.ClienteId); cmd.Parameters.AddWithValue("$p", v.Produto.Trim());
            cmd.Parameters.AddWithValue("$vt", (double)v.ValorTotal); cmd.Parameters.AddWithValue("$en", (double)v.Entrada);
            cmd.Parameters.AddWithValue("$d", v.DataVenda.ToString("yyyy-MM-dd")); cmd.Parameters.AddWithValue("$fp", v.FormaPagamento);
            cmd.Parameters.AddWithValue("$np", n); cmd.Parameters.AddWithValue("$pv", v.PrimeiraVencimento.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$iv", Math.Max(1, v.IntervaloDias)); cmd.Parameters.AddWithValue("$o", (v.Observacao ?? "").Trim());
            vendaId = Convert.ToInt64(cmd.ExecuteScalar());
        }
        InserirParcelas(c, tx, vendaId, financiado, n, v.PrimeiraVencimento);
        tx.Commit();
        return (int)vendaId;
    }

    /// <summary>Edita uma venda que ainda não tem pagamentos e regenera as parcelas.</summary>
    public void AtualizarVenda(Venda v)
    {
        if (v.Id <= 0) throw new ArgumentException("Venda inválida.");
        ValidarVenda(v);
        var financiado = v.ValorTotal - v.Entrada;
        var n = financiado <= 0 ? 0 : Math.Max(1, v.NumParcelas);
        using var c = Open();
        using var tx = c.BeginTransaction();

        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT status FROM vendas WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", v.Id);
            var status = cmd.ExecuteScalar()?.ToString();
            if (status == null) throw new InvalidOperationException("Venda não encontrada.");
            if (string.Equals(status, "Cancelada", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Venda cancelada não pode ser editada. Lance uma nova venda se precisar.");
        }
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT COUNT(*) FROM pagamentos WHERE venda_id=$id";
            cmd.Parameters.AddWithValue("$id", v.Id);
            if (Convert.ToInt64(cmd.ExecuteScalar()) > 0)
                throw new InvalidOperationException("Esta venda já tem pagamentos registrados e não pode ser editada. Se precisar corrigir, cancele a venda (o histórico é preservado) e lance outra.");
        }
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT COUNT(*) FROM clientes WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", v.ClienteId);
            if (Convert.ToInt64(cmd.ExecuteScalar()) == 0) throw new ArgumentException("Cliente não encontrado.");
        }
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"UPDATE vendas SET cliente_id=$cid, produto=$p, valor_total=$vt, entrada=$en, data_venda=$d,
forma_pagamento=$fp, num_parcelas=$np, primeira_vencimento=$pv, observacao=$o WHERE id=$id";
            cmd.Parameters.AddWithValue("$cid", v.ClienteId); cmd.Parameters.AddWithValue("$p", v.Produto.Trim());
            cmd.Parameters.AddWithValue("$vt", (double)v.ValorTotal); cmd.Parameters.AddWithValue("$en", (double)v.Entrada);
            cmd.Parameters.AddWithValue("$d", v.DataVenda.ToString("yyyy-MM-dd")); cmd.Parameters.AddWithValue("$fp", v.FormaPagamento);
            cmd.Parameters.AddWithValue("$np", n); cmd.Parameters.AddWithValue("$pv", v.PrimeiraVencimento.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$o", (v.Observacao ?? "").Trim()); cmd.Parameters.AddWithValue("$id", v.Id);
            cmd.ExecuteNonQuery();
        }
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE registro_avisos SET parcela_id=NULL WHERE parcela_id IN (SELECT id FROM parcelas WHERE venda_id=$id)";
            cmd.Parameters.AddWithValue("$id", v.Id);
            cmd.ExecuteNonQuery();
        }
        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM parcelas WHERE venda_id=$id";
            cmd.Parameters.AddWithValue("$id", v.Id);
            cmd.ExecuteNonQuery();
        }
        InserirParcelas(c, tx, v.Id, financiado, n, v.PrimeiraVencimento);
        tx.Commit();
    }

    public bool VendaTemPagamentos(int vendaId)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM pagamentos WHERE venda_id=$id";
        cmd.Parameters.AddWithValue("$id", vendaId);
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    }

    /// <summary>Cancela a venda sem apagar o histórico: ela deixa de contar como saldo a receber.</summary>
    public void CancelarVenda(int vendaId)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE vendas SET status='Cancelada' WHERE id=$id AND status <> 'Cancelada'";
        cmd.Parameters.AddWithValue("$id", vendaId);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("Venda não encontrada ou já cancelada.");
    }

    public List<Venda> ListVendas()
    {
        var list = new List<Venda>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT v.id,v.cliente_id,cl.nome,v.produto,v.valor_total,v.entrada,v.data_venda,v.forma_pagamento,
       v.num_parcelas,v.primeira_vencimento,v.intervalo_dias,v.observacao,v.status,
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
                Status = r.GetString(12), ValorPago = Convert.ToDecimal(r.GetDouble(13))
            });
        }
        return list;
    }

    public void DeleteVenda(int id)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        using (var checa = c.CreateCommand())
        {
            checa.Transaction = tx;
            checa.CommandText = "SELECT COUNT(*) FROM pagamentos WHERE venda_id=$id";
            checa.Parameters.AddWithValue("$id", id);
            if (Convert.ToInt64(checa.ExecuteScalar()) > 0)
                throw new InvalidOperationException("Esta venda tem pagamentos registrados. Use cancelar para preservar o histórico.");
        }
        void Run(string sql)
        {
            using var cmd = c.CreateCommand(); cmd.Transaction = tx; cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("$id", id); cmd.ExecuteNonQuery();
        }
        Run("DELETE FROM registro_avisos WHERE parcela_id IN (SELECT id FROM parcelas WHERE venda_id=$id)");
        Run("DELETE FROM parcelas WHERE venda_id=$id");
        Run("DELETE FROM vendas WHERE id=$id");
        tx.Commit();
    }

    public decimal SaldoVenda(int vendaId)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT COALESCE(SUM(p.valor-p.valor_pago),0) FROM parcelas p JOIN vendas v ON v.id=p.venda_id
WHERE p.venda_id=$id AND v.status <> 'Cancelada'";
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
       COALESCE((SELECT SUM(pp.valor-pp.valor_pago) FROM parcelas pp JOIN vendas vv ON vv.id=pp.venda_id WHERE vv.cliente_id=cl.id AND vv.status <> 'Cancelada' AND pp.valor_pago<pp.valor),0) AS saldo_cliente
FROM parcelas p
JOIN vendas v ON v.id=p.venda_id
JOIN clientes cl ON cl.id=v.cliente_id
WHERE p.valor_pago < p.valor - 0.001 AND v.status <> 'Cancelada'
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
       cl.id,cl.nome,cl.telefone,v.produto,v.status,
       COALESCE((SELECT SUM(pp.valor-pp.valor_pago) FROM parcelas pp JOIN vendas vv ON vv.id=pp.venda_id WHERE vv.cliente_id=cl.id AND vv.status <> 'Cancelada' AND pp.valor_pago<pp.valor),0) AS saldo_cliente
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
            var statusVenda = r.GetString(10);
            string status;
            if (valorPago >= valor - 0.001m) status = "Paga";
            else if (string.Equals(statusVenda, "Cancelada", StringComparison.OrdinalIgnoreCase)) status = "Cancelada";
            else if (venc.Date < hoje) status = "Vencida";
            else if (venc.Date == hoje) status = "Vence hoje";
            else if (venc.Date <= hoje.AddDays(DiasAlerta)) status = "Próxima";
            else status = "Aberta";
            if (valorPago > 0 && valorPago < valor - 0.001m && status != "Cancelada") status += " (parcial)";
            list.Add(new ParcelaPendente
            {
                ParcelaId = r.GetInt32(0), VendaId = r.GetInt32(1), Numero = r.GetInt32(2), Vencimento = venc,
                Valor = valor, ValorPago = valorPago,
                ClienteId = r.GetInt32(6), ClienteNome = r.GetString(7), Telefone = r.GetString(8), Produto = r.GetString(9),
                SaldoCliente = Convert.ToDecimal(r.GetDouble(11)), Status = status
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
            cmd.Transaction = tx; cmd.CommandText = "SELECT cliente_id, status FROM vendas WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", vendaId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new InvalidOperationException("Venda não encontrada.");
            if (string.Equals(r.GetString(1), "Cancelada", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Não é possível registrar pagamento em uma venda cancelada.");
            clienteId = r.GetInt32(0);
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
        cmd.CommandText = @"SELECT COALESCE(SUM(p.valor-p.valor_pago),0) FROM parcelas p JOIN vendas v ON v.id=p.venda_id
WHERE p.venda_id=$id AND v.status <> 'Cancelada'";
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
  CASE WHEN pg.confirmado_em IS NOT NULL THEN 'Confirmado' ELSE 'Aviso pendente' END AS status,
  pg.confirmado_em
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
                Forma = r.GetString(6), Observacao = r.GetString(7), Status = r.GetString(8),
                ConfirmadoEm = r.IsDBNull(9) ? null : DateTime.Parse(r.GetString(9))
            });
        }
        return list;
    }

    public Pagamento GetPagamento(int id)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
SELECT pg.id,pg.venda_id,pg.cliente_id,cl.nome,pg.data_pagamento,pg.valor,pg.forma,pg.observacao,
  CASE WHEN pg.confirmado_em IS NOT NULL THEN 'Confirmado' ELSE 'Aviso pendente' END AS status,
  pg.confirmado_em
FROM pagamentos pg JOIN clientes cl ON cl.id=pg.cliente_id WHERE pg.id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Pagamento
        {
            Id = r.GetInt32(0), VendaId = r.GetInt32(1), ClienteId = r.GetInt32(2), ClienteNome = r.GetString(3),
            DataPagamento = DateTime.Parse(r.GetString(4)), Valor = Convert.ToDecimal(r.GetDouble(5)),
            Forma = r.GetString(6), Observacao = r.GetString(7), Status = r.GetString(8),
            ConfirmadoEm = r.IsDBNull(9) ? null : DateTime.Parse(r.GetString(9))
        };
    }

    /// <summary>Marca o pagamento como confirmado (aviso de confirmação aberto/enviado).</summary>
    public void MarcarPagamentoConfirmado(int pagamentoId)
    {
        using var c = Open();
        Exec(c, "UPDATE pagamentos SET confirmado_em=COALESCE(confirmado_em, datetime('now','localtime')) WHERE id=$id",
            cmd => cmd.Parameters.AddWithValue("$id", pagamentoId));
    }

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
    /// <summary>Gera uma cópia consistente do banco (backup nativo do SQLite, seguro mesmo com o app aberto).</summary>
    public string BackupNow(string pasta, string prefixo = "credifacil-backup")
    {
        if (string.IsNullOrWhiteSpace(pasta)) throw new ArgumentException("Escolha uma pasta de backup nas Configurações.");
        Directory.CreateDirectory(pasta);
        var carimbo = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var dest = Path.Combine(pasta, $"{prefixo}-{carimbo}.db");
        var sufixo = 1;
        while (File.Exists(dest)) dest = Path.Combine(pasta, $"{prefixo}-{carimbo}-{++sufixo}.db");
        using (var origem = Open())
        using (var destino = new SqliteConnection($"Data Source={dest};Pooling=False"))
        {
            destino.Open();
            origem.BackupDatabase(destino);
        }
        foreach (var old in new DirectoryInfo(pasta).GetFiles($"{prefixo}-*.db").OrderByDescending(f => f.LastWriteTime).Skip(30))
        {
            try { old.Delete(); } catch { /* mantém o backup atual */ }
        }
        SetConfig("ultimo_backup_dia", DateTime.Today.ToString("yyyy-MM-dd"));
        return dest;
    }

    /// <summary>
    /// Restaura o banco a partir de um arquivo de backup, validando o arquivo antes.
    /// Salva uma cópia de segurança do estado atual e retorna o caminho dessa cópia.
    /// </summary>
    public string RestoreBackup(string arquivoBackup)
    {
        if (string.IsNullOrWhiteSpace(arquivoBackup) || !File.Exists(arquivoBackup))
            throw new ArgumentException("Arquivo de backup não encontrado.");

        // 1) Valida o arquivo escolhido antes de tocar no banco atual.
        using (var teste = new SqliteConnection($"Data Source={arquivoBackup};Mode=ReadOnly;Pooling=False"))
        {
            teste.Open();
            using var cmd = teste.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check";
            var resultado = Convert.ToString(cmd.ExecuteScalar());
            if (!string.Equals(resultado, "ok", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("O arquivo escolhido não é um backup válido (falhou na verificação de integridade).");
            foreach (var tabela in new[] { "clientes", "vendas", "parcelas", "pagamentos", "config" })
            {
                cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=$t";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("$t", tabela);
                if (Convert.ToInt64(cmd.ExecuteScalar()) == 0)
                    throw new InvalidOperationException($"O arquivo escolhido não parece ser um backup do Controle de Vendas (falta a tabela {tabela}).");
            }
        }

        // 2) Guarda uma cópia do estado atual antes de substituir.
        var seguranca = "";
        var pastaBackup = GetConfig("pasta_backup");
        if (!string.IsNullOrWhiteSpace(pastaBackup))
        {
            try { seguranca = BackupNow(pastaBackup, "credifacil-antes-de-restaurar"); }
            catch { seguranca = ""; }
        }
        if (string.IsNullOrEmpty(seguranca))
        {
            seguranca = $"{_path}.antes-de-restaurar-{DateTime.Now:yyyyMMdd-HHmmss}.db";
            File.Copy(_path, seguranca, overwrite: true);
        }

        // 3) Consolida o WAL e substitui o banco principal.
        try { using var c = Open(); Exec(c, "PRAGMA wal_checkpoint(TRUNCATE)"); } catch { /* segue com a cópia */ }
        File.Copy(arquivoBackup, _path, overwrite: true);
        foreach (var sufixo in new[] { "-wal", "-shm" })
        {
            var aux = _path + sufixo;
            try { if (File.Exists(aux)) File.Delete(aux); } catch { /* será recriado pelo SQLite */ }
        }
        Initialize();
        return seguranca;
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
