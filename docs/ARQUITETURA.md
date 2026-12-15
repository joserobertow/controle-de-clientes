# Arquitetura — Controle de Clientes (Windows)

## Decisões (escopo fechado)

- Uso em **1 PC**; sem login; backup local automático.
- Fonte da verdade: **SQLite local** (`%LOCALAPPDATA%\CrediFacil\credifacil.db`).
- WhatsApp: **link `wa.me` com 1 clique** (custo zero, sem risco de bloqueio), com camada `WhatsAppHelper` trocável por API oficial no futuro.
- Excel: **espelho** em pasta OneDrive, gerado pelo app (ClosedXML), somente leitura.

## Stack

| Camada | Tecnologia | Motivo |
|---|---|---|
| Desktop | C# / .NET 8 / Windows Forms | Nativo no Windows, executável único publicável, simples para usuário não técnico |
| Banco | SQLite (`Microsoft.Data.Sqlite`) | Arquivo único, zero servidor, backup por cópia de arquivo |
| Excel | ClosedXML | Gera `.xlsx` sem depender do Office instalado |
| WhatsApp | `wa.me` + templates no banco | Sem API paga, sem sessão de celular, sem risco de ban |
| Agendador | Timer interno (abertura + horário) | Verificação de backup e alertas enquanto o app está aberto |

## Regras de negócio

1. **Parcelas:** ao salvar uma venda, `financiado = valor_total - entrada`. Se `financiado <= 0`, nenhuma parcela é gerada. Caso contrário, geram-se `num_parcelas` parcelas: as `n-1` primeiras com `round(financiado/n, 2)` e a última com o resíduo, para a soma bater exatamente. Vencimentos mensais: parcela `i` vence em `primeira_vencimento.AddMonths(i-1)` — sempre no mesmo dia do mês do 1º vencimento (limitado ao último dia do mês quando necessário, ex.: dia 31 → 28/02).
2. **Pagamentos (FIFO):** um pagamento é alocado às parcelas pendentes mais antigas primeiro (`pagamento_alocacoes`), atualizando `parcelas.valor_pago`. Pagamento parcial deixa a parcela **parcialmente paga**; pagamento maior que o saldo da venda é recusado.
3. **Saldo devedor (cliente ou venda):** `SUM(parcelas.valor - parcelas.valor_pago)` — sempre calculado.
4. **Status derivado:** paga / vencida / vence hoje / próxima (dentro dos dias configurados) / aberta (+ sufixo parcial).
5. **Exemplo:** R$ 5.000,00, entrada 0, 10 parcelas mensais → parcelas de R$ 500,00. Pagamentos mensais de R$ 500,00 baixam uma parcela por mês; se pagar R$ 300,00, a parcela fica parcial e o saldo reduz R$ 300,00.

## Sincronização com Excel/OneDrive

- O caminho do arquivo fica em `config.caminho_excel` (padrão: pasta `CrediFacil` dentro do OneDrive, se a variável `OneDrive` existir; senão, `Documentos\CrediFacil`).
- Após cada cadastro/pagamento/exclusão, o app regenera o arquivo (via arquivo temporário + cópia) com as abas `Clientes`, `VendasParcelas` e `Pagamentos`.
- A pasta é sincronizada pelo próprio OneDrive do Windows. **Não há importação da planilha de volta** no MVP: se precisar lançar algo, lance no app.

## WhatsApp

- Mensagem montada a partir de templates (`antes_vencimento`, `dia_vencimento`, `vencido`, `confirmacao_pagamento`) com variáveis `{nome}`, `{produto}`, `{numero}`, `{valorParcela}`, `{vencimento}`, `{saldo}`, `{valorPagamento}`, `{dataPagamento}`.
- Telefone normalizado para `55 + DDD + número`; URL `https://wa.me/<tel>?text=<mensagem>` aberta no navegador/WhatsApp.
- Cada envio manual é registrado em `registro_avisos`.

## Backup e alertas

- Backup diário automático ao abrir (e botão manual): cópia do `.db` para a pasta configurada, mantendo os últimos 30.
- Timer de 1 hora atualiza dashboard/alertas e tenta o backup do dia, sem travar a interface.
- Alerta de saldo acima de valor configurável aparece no dashboard/listas (clientes com parcela vencida); não há toast do Windows no MVP.

## Limitações e próximos passos possíveis

1. Multiusuário/rede: migrar SQLite para banco em rede ou API + nuvem.
2. WhatsApp automático oficial: trocar `WhatsAppHelper` por provedor (Meta/Z-API/Twilio) com templates aprovados.
3. Excel bidirecional via Microsoft Graph (exige app registrado no Azure e tratamento de conflitos).
4. PDF, parcelamento com juros, multa/atraso, impressão de carnê.
