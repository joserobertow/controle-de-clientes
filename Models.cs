namespace CrediFacil;

public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Telefone { get; set; } = "";
    public string Endereco { get; set; } = "";
    public string Email { get; set; } = "";
    public string Observacao { get; set; } = "";
    public decimal SaldoDevedor { get; set; }
    public string Status { get; set; } = "";
}

public class Venda
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string ClienteNome { get; set; } = "";
    public string Produto { get; set; } = "";
    public decimal ValorTotal { get; set; }
    public decimal Entrada { get; set; }
    public DateTime DataVenda { get; set; }
    public string FormaPagamento { get; set; } = "Fiado";
    public int NumParcelas { get; set; } = 1;
    public DateTime PrimeiraVencimento { get; set; }
    public int IntervaloDias { get; set; } = 30;
    public string Observacao { get; set; } = "";
    public string Status { get; set; } = "Ativa";
    public bool Cancelada => string.Equals(Status, "Cancelada", StringComparison.OrdinalIgnoreCase);
    public decimal ValorFinanciado => ValorTotal - Entrada;
    public decimal Saldo => Cancelada ? 0m : ValorFinanciado - ValorPago;
    public decimal ValorPago { get; set; }
    public int Progresso => ValorFinanciado <= 0 ? 100 : Math.Clamp((int)Math.Round(ValorPago * 100m / ValorFinanciado), 0, 100);
}

public class Parcela
{
    public int Id { get; set; }
    public int VendaId { get; set; }
    public int Numero { get; set; }
    public DateTime Vencimento { get; set; }
    public decimal Valor { get; set; }
    public decimal ValorPago { get; set; }
    public decimal Saldo => Valor - ValorPago;
    public bool Paga => Saldo <= 0.001m;
}

public class ParcelaPendente
{
    public int ParcelaId { get; set; }
    public int VendaId { get; set; }
    public int ClienteId { get; set; }
    public string ClienteNome { get; set; } = "";
    public string Telefone { get; set; } = "";
    public string Produto { get; set; } = "";
    public int Numero { get; set; }
    public DateTime Vencimento { get; set; }
    public decimal Valor { get; set; }
    public decimal ValorPago { get; set; }
    public decimal SaldoParcela => Valor - ValorPago;
    public decimal SaldoCliente { get; set; }
    public string Status { get; set; } = "";
    public bool Selecionado { get; set; }
}

public class Pagamento
{
    public int Id { get; set; }
    public int VendaId { get; set; }
    public int ClienteId { get; set; }
    public string ClienteNome { get; set; } = "";
    public DateTime DataPagamento { get; set; }
    public decimal Valor { get; set; }
    public string Forma { get; set; } = "";
    public string Observacao { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime? ConfirmadoEm { get; set; }
}

public class ClienteInadimplente
{
    public string Cliente { get; set; } = "";
    public string Telefone { get; set; } = "";
    public int ParcelasVencidas { get; set; }
    public decimal ValorEmAtraso { get; set; }
    public decimal SaldoTotalCliente { get; set; }
}

public class RegistroAviso
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string ClienteNome { get; set; } = "";
    public int? ParcelaId { get; set; }
    public string Tipo { get; set; } = "";
    public string Canal { get; set; } = "wa.me";
    public string Mensagem { get; set; } = "";
    public DateTime CriadoEm { get; set; }
}
