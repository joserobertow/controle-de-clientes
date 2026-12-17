# Arquitetura — Controle de Vendas (Windows)

## Decisões (escopo fechado)

- Uso em **1 PC**; sem login; backup local automático com restauração pelo app.
- Fonte da verdade: **SQLite local** (`%LOCALAPPDATA%\CrediFacil\credifacil.db`).
- WhatsApp: **link `wa.me` com 1 clique** (custo zero, sem risco de bloqueio), com camada `WhatsAppHelper` trocável por API oficial no futuro.
- Excel: **espelho** em pasta OneDrive, gerado pelo app (ClosedXML), somente leitura.

## Stack

| Camada | Tecnologia | Motivo |
|---|---|---|
| Desktop | C# / .NET 8 / Windows Forms | Nativo no Windows, executável único publicável, simples para usuário não técnico |
| Banco | SQLite (`Microsoft.Data.Sqlite`) em modo WAL, timeout 5 s, sem pool | Arquivo único, zero servidor, backup online nativo |
| Excel | ClosedXML | Gera `.xlsx` sem depender do Office instalado |
| WhatsApp | `wa.me` + templates no banco | Sem API paga, sem sessão de celular, sem risco de ban |
| Agendador | Timer interno (abertura + horário) | Verificação de backup e atualização de dashboard/avisos enquanto o app está aberto |
| Processo | Mutex de instância única + handler global de exceções com log | Evita duas cópias gravando no mesmo banco e evita fechar com erro não tratado |

## Regras de negócio

1. **Parcelas:** ao salvar uma venda, `financiado = valor_total - entrada`. Se `financiado <= 0`, nenhuma parcela é gerada. Caso contrário, geram-se `num_parcelas` parcelas: as `n-1` primeiras com `round(financiado/n, 2)` e a última com o resíduo, para a soma bater exatamente. Vencimentos mensais: parcela `i` vence em `primeira_vencimento.AddMonths(i-1)` — sempre no mesmo dia do mês do 1º vencimento (limitado ao último dia do mês quando necessário, ex.: dia 31 → 28/02).
2. **Edição de venda:** permitida somente sem pagamentos (`AtualizarVenda`); os dados são atualizados e as parcelas são regeneradas na mesma transação. Avisos ligados às parcelas antigas mantêm o histórico (vínculo `parcela_id` vira nulo).
3. **Cancelamento:** venda com pagamentos não é apagada; recebe `status='Cancelada'`. Vendas canceladas não entram em saldo devedor, dashboard, parcelas pendentes, avisos nem aceitam pagamento, mas seus pagamentos permanecem no histórico e no Excel. Venda sem pagamentos pode ser excluída de verdade.
4. **Pagamentos (FIFO):** um pagamento é alocado às parcelas pendentes mais antigas primeiro (`pagamento_alocacoes`), atualizando `parcelas.valor_pago`. Pagamento parcial deixa a parcela **parcialmente paga**; pagamento maior que o saldo da venda é recusado.
5. **Saldo devedor (cliente ou venda):** `SUM(parcelas.valor - parcelas.valor_pago)` considerando apenas vendas não canceladas — sempre calculado.
6. **Status de parcela:** paga / vencida / vence hoje / próxima (dentro dos dias configurados) / aberta / cancelada (+ sufixo parcial quando aplicável).
7. **Confirmação de pagamento:** gravada em `pagamentos.confirmado_em` quando o aviso de confirmação é aberto/enviado; o status exibido é `Confirmado` ou `Aviso pendente`.
8. **Telefone:** normalizado para `55 + DDD + número`; a validação exige 10 ou 11 dígitos (com ou sem prefixo 55) tanto no cadastro quanto antes de montar a URL do `wa.me`.
9. **Mensagens:** valores e datas formatados com cultura `pt-BR` fixa; `{nome}` usa o primeiro nome do cliente.

## Migrações de banco

`Database.Initialize` cria o schema com `CREATE TABLE IF NOT EXISTS` e aplica migrações incrementais: adiciona `vendas.status` (padrão `Ativa`) e `pagamentos.confirmado_em` quando ausentes. Ao adicionar `confirmado_em`, o status que antes era deduzido de `registro_avisos` é preenchido uma única vez (melhor esforço), preservando a visualização de bancos antigos.

## Sincronização com Excel/OneDrive

- O caminho do arquivo fica em `config.caminho_excel` (padrão: pasta `CrediFacil` dentro do OneDrive, se a variável `OneDrive` existir; senão, `Documentos\CrediFacil`).
- Após cada cadastro/pagamento/exclusão, o app regenera o arquivo (via arquivo temporário + cópia) com as abas `Clientes`, `VendasParcelas` (situação inclui `Cancelada`) e `Pagamentos`.
- A pasta é sincronizada pelo próprio OneDrive do Windows. **Não há importação da planilha de volta**: se precisar lançar algo, lance no app.

## WhatsApp

- Mensagem montada a partir de templates (`antes_vencimento`, `dia_vencimento`, `vencido`, `confirmacao_pagamento`) com variáveis `{nome}`, `{produto}`, `{numero}`, `{valorParcela}`, `{valorParcelaSaldo}`, `{vencimento}`, `{saldo}`, `{valorPagamento}`, `{dataPagamento}`.
- URL `https://wa.me/<tel>?text=<mensagem>` aberta no navegador/WhatsApp. A URL é montada e validada antes de registrar o aviso.
- Cada envio manual é registrado em `registro_avisos`.

## Backup, restauração e alertas

- Backup diário automático ao abrir (e botão manual em Relatórios): usa `BackupDatabase` do SQLite (cópia consistente mesmo com o banco aberto) para a pasta configurada, mantendo os últimos 30.
- Restauração pelo app (`RestoreBackup`): valida `PRAGMA integrity_check` e a existência das tabelas principais, cria uma cópia de segurança do estado atual (`credifacil-antes-de-restaurar-*.db`), consolida o WAL, substitui o arquivo principal, remove `-wal`/`-shm` e reaplica as migrações. Conexões usam `Pooling=False` para que nenhum arquivo fique preso.
- Timer de 1 hora atualiza dashboard/avisos e tenta o backup do dia, sem travar a interface.
- Alerta de saldo acima de valor configurável aparece no dashboard/listas (clientes com parcela vencida); não há toast do Windows.

## Erros e instância única

- `Program.Main` registra `Application.ThreadException` e `AppDomain.UnhandledException`; o erro vai para `%LOCALAPPDATA%\CrediFacil\logs\erros-AAAA-MM-DD.log` e o usuário recebe um aviso amigável.
- Um `Mutex` nomeado (`Local\CrediFacilControleDeVendas`) impede duas instâncias simultâneas.

## Limitações e próximos passos possíveis

1. Multiusuário/rede: migrar SQLite para banco em rede ou API + nuvem.
2. WhatsApp automático oficial: trocar `WhatsAppHelper` por provedor (Meta/Z-API/Twilio) com templates aprovados.
3. Excel bidirecional via Microsoft Graph (exige app registrado no Azure e tratamento de conflitos).
4. PDF, parcelamento com juros, multa/atraso, impressão de carnê e recibo.
5. Testes automatizados e CI de release dentro do repositório.
