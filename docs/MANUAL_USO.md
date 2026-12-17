# Manual básico de uso — Controle de Vendas

## 1. Primeiro uso

1. Abra o **Controle de Vendas** (`Controle de Vendas.exe`). Na primeira vez, ele cria o banco em `%LOCALAPPDATA%\CrediFacil\credifacil.db` e os backups em `Documentos\CrediFacil\backups`.
2. Vá em **Configurações** e aponte **Planilha Excel** para uma pasta do seu OneDrive (ex.: `OneDrive\CrediFacil\credifacil.xlsx`).
3. Ajuste **Alertar dias antes** (padrão: 3) e os textos em **Modelo de mensagem**, se quiser.

## 2. Cadastrar um cliente

1. Página **Clientes** → preencha **Nome** e **Telefone/WhatsApp com DDD** (endereço e e-mail são opcionais). O telefone precisa ter DDD + número (10 ou 11 dígitos).
2. Clique em **Salvar cliente**.
3. Para achar depois, use a caixa **Buscar** (nome ou telefone). Clique numa linha para editar os dados dela.

## 3. Lançar uma venda a prazo

1. Página **Vendas / Dívidas** → selecione o **cliente**, informe **produto/serviço**, **valor total** e, se houver, a **entrada**.
2. Informe o **nº de parcelas** e o **1º vencimento**. As parcelas seguintes vencem no mesmo dia do 1º vencimento (ex.: dia 15 → todo dia 15; se o dia não existir no mês, vence no último dia daquele mês).
3. Clique em **Salvar venda**. As parcelas e o saldo já aparecem na lista, com a barra de progresso do que já foi pago.

Exemplo rápido: total R$ 1.200, entrada R$ 200, 5 parcelas mensais → 5 parcelas de R$ 200, sempre no dia do 1º vencimento.

### Editar uma venda

1. Selecione a venda na lista e clique em **Editar venda**.
2. Altere os campos e clique em **Salvar alterações**. As parcelas são recalculadas.
3. Só é possível editar vendas **sem pagamentos registrados**. Se a venda já tiver pagamentos, use **Excluir venda** (ela será cancelada, preservando o histórico) e lance outra.

### Excluir ou cancelar uma venda

- **Sem pagamentos:** a venda e suas parcelas são excluídas de verdade.
- **Com pagamentos:** a venda é marcada como **Cancelada** (situação na lista). Ela deixa de contar como saldo a receber, some das parcelas pendentes/avisos e não aceita novos pagamentos — mas os pagamentos já recebidos continuam no histórico.

## 4. Registrar um pagamento

1. Página **Pagamentos** → escolha a **venda** (só aparecem vendas ativas com saldo), informe **data**, **valor** e a **forma** (Dinheiro, Pix, Cartão, Boleto ou Outro).
2. Clique em **Registrar pagamento**. O valor baixa primeiro na parcela mais antiga; o saldo devedor é recalculado na hora.
3. Pagamento parcial é permitido (a parcela fica “parcial”). O pagamento novo já fica selecionado no histórico.
4. Para avisar o cliente, selecione o pagamento no histórico e clique em **Enviar confirmação no WhatsApp**. Ao fazer isso, a coluna **Confirmação** muda de “Aviso pendente” para **Confirmado**.

## 5. Avisos de vencimento no WhatsApp

1. Página **Avisos / WhatsApp** → filtre por **Todos**, **Só vencidos** ou **Próximos do vencimento**.
2. Selecione a parcela (ou marque várias com o checkbox) e clique em **Abrir WhatsApp do cliente selecionado** ou **Abrir WhatsApp dos selecionados**. O WhatsApp abre já com o texto pronto — basta conferir e clicar em **Enviar**.
3. A pré-visualização da mensagem aparece ao lado da lista. Cada aviso é guardado no histórico (página **Relatórios**).

## 6. Dashboard e relatórios

- **Dashboard:** total a receber, total vencido, próximos vencimentos, recebido no mês (com tendência vs. mês anterior) e clientes inadimplentes.
- **Relatórios:** escolha o período e clique em **Atualizar relatórios** para ver cards de resumo, gráfico de recebimentos por semana, saldos por cliente, pagamentos do período e histórico de avisos. **Exportar relatório em Excel** salva um `.xlsx` com essas visões.

## 7. Backup e restauração

- O app faz backup automático uma vez por dia ao abrir (pasta configurada em **Configurações**) e mantém os últimos 30.
- Para forçar um agora: **Relatórios → Fazer backup agora**.
- Para **restaurar**: **Configurações → Restaurar backup** → escolha o arquivo `.db`. O app confere se o arquivo é um backup válido, salva antes uma cópia do estado atual (`credifacil-antes-de-restaurar-*.db`) e substitui os dados. Não é preciso fechar o app nem copiar arquivos manualmente.

## 8. Erros e log

- Se algo inesperado acontecer, o app mostra um aviso, continua aberto e grava os detalhes em `%LOCALAPPDATA%\CrediFacil\logs\erros-AAAA-MM-DD.log`. Anexe esse arquivo se precisar de suporte.
- O app não abre duas vezes ao mesmo tempo: se já estiver aberto, avisa e não duplica a janela.

## Dúvidas frequentes

- **A planilha do Excel não atualizou?** Feche o arquivo no Excel (pode travar a gravação) e clique em **Configurações → Regenerar Excel agora**.
- **Posso editar a planilha para lançar clientes?** Não: lance no app. A planilha é um espelho para consulta/compartilhamento.
- **O aviso automático sai com o app fechado?** Não — o WhatsApp aqui é de 1 clique. Deixe o app aberto na máquina da loja para ver os alertas do dia.
- **O que acontece com o saldo de uma venda cancelada?** Ela sai do saldo a receber e do status do cliente; os pagamentos já registrados continuam no histórico e nos relatórios.
