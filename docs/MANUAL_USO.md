# Manual básico de uso — Controle de Clientes

## 1. Primeiro uso

1. Abra o app. Na primeira vez, ele cria o banco em `%LOCALAPPDATA%\CrediFacil\credifacil.db` e os backups em `Documentos\CrediFacil\backups`.
2. Vá em **Configurações** e aponte **Planilha Excel** para uma pasta do seu OneDrive (ex.: `OneDrive\CrediFacil\credifacil.xlsx`).
3. Ajuste **Alertar dias antes** (padrão: 3) e os textos em **Modelo de mensagem**, se quiser.

## 2. Cadastrar um cliente

1. Aba **Clientes** → preencha **Nome** e **Telefone/WhatsApp com DDD** (CPF, endereço e e-mail são opcionais).
2. Clique em **Salvar cliente**.
3. Para achar depois, use a caixa **Buscar** (nome, telefone ou CPF). Clique numa linha para editar os dados dela.

## 3. Lançar uma venda a prazo

1. Aba **Vendas / Dívidas** → selecione o **cliente**, informe **produto/serviço**, **valor total** e, se houver, a **entrada**.
2. Informe o **nº de parcelas** e o **1º vencimento**. As parcelas seguintes vencem no mesmo dia todo mês (ex.: dia 15).
3. Clique em **Salvar venda e gerar parcelas**. As parcelas e o saldo já aparecem na lista.

Exemplo rápido: total R$ 1.200, entrada R$ 200, 5 parcelas mensais → 5 parcelas de R$ 200, sempre no dia do 1º vencimento.

## 4. Registrar um pagamento

1. Aba **Pagamentos** → escolha a **venda** (só aparecem vendas com saldo), informe **data**, **valor** e **forma**.
2. Clique em **Registrar pagamento**. O valor baixa primeiro na parcela mais antiga; o saldo devedor é recalculado na hora.
3. Pagamento parcial é permitido (a parcela fica “parcial”). Para avisar o cliente, clique em **Enviar confirmação no WhatsApp** logo após registrar.

## 5. Avisos de vencimento no WhatsApp

1. Aba **Avisos / WhatsApp** → filtre por **Todos**, **Só vencidos** ou **Próximos do vencimento**.
2. Selecione a parcela e clique em **Abrir WhatsApp do cliente selecionado**. O WhatsApp abre já com o texto pronto (nome, valor, vencimento e saldo) — basta conferir e clicar em **Enviar**.
3. Cada aviso é guardado no histórico (aba **Relatórios**).

## 6. Dashboard e relatórios

- **Dashboard:** total a receber, total vencido, próximos vencimentos, recebido no mês e clientes inadimplentes.
- **Relatórios:** escolha o período e clique em **Atualizar relatórios** para ver saldos, pagamentos do período e histórico de avisos. **Exportar relatório em Excel** salva um `.xlsx` com essas três visões.

## 7. Backup

- O app faz backup automático uma vez por dia ao abrir (pasta configurada em **Configurações**).
- Para forçar um agora: **Relatórios → Fazer backup agora**.
- Para restaurar: feche o app, substitua o arquivo `%LOCALAPPDATA%\CrediFacil\credifacil.db` pela cópia desejada (faça antes uma cópia do atual).

## Dúvidas frequentes

- **A planilha do Excel não atualizou?** Feche o arquivo no Excel (pode travar a gravação) e clique em **Configurações → Regenerar planilha Excel agora**.
- **Posso editar a planilha para lançar clientes?** No MVP, não: lance no app. A planilha é um espelho para consulta/compartilhamento.
- **O aviso automático sai com o app fechado?** Não no MVP — o WhatsApp aqui é de 1 clique. Deixe o app aberto na máquina da loja para ver os alertas do dia.
