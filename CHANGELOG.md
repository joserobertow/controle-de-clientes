# Changelog — Controle de Vendas

## [1.0.9] — 2026-12-16

### Nome e identidade
- Nome definitivo do app: **Controle de Vendas** (título da janela, cabeçalho da sidebar, mensagens, produto do executável).
- Executável publicado como `ControleDeVendas.exe` e distribuído como `Controle de Vendas.exe`.
- Versão exibida no rodapé da sidebar agora vem do assembly (não fica mais fixa em “v1.0.7”).

### Backup e restauração
- Backup agora usa o backup nativo do SQLite (`BackupDatabase`): cópia consistente mesmo com o app aberto.
- Novo botão **Restaurar backup** em Configurações: valida o arquivo (integridade + tabelas), salva uma cópia de segurança do estado atual e restaura sem precisar fechar o app.

### Vendas
- **Editar venda** enquanto não há pagamentos: os dados são atualizados e as parcelas recalculadas.
- **Excluir venda** com pagamentos agora **cancela** a venda (situação “Cancelada”), preservando todo o histórico de pagamentos; vendas sem pagamentos continuam sendo excluídas de verdade.
- Vendas canceladas deixam de contar em saldo devedor, dashboard, avisos e parcelas pendentes; não aceitam novos pagamentos.
- Campo **Observação** da venda agora aparece no formulário; a dica do 1º vencimento acompanha a data escolhida (antes era fixa em “15/12”).

### Pagamentos
- Status de confirmação (**Confirmado / Aviso pendente**) gravado na coluna `pagamentos.confirmado_em` em vez de deduzido do histórico de avisos.
- A confirmação pode ser enviada para qualquer pagamento selecionado no histórico (não só para o último registrado).
- Pagamento recém-registrado fica selecionado no histórico e o filtro de datas se ajusta para exibi-lo.

### Robustez
- Instância única: não é possível abrir duas cópias do app ao mesmo tempo.
- Tratamento global de erros com log em `%LOCALAPPDATA%\CrediFacil\logs\erros-AAAA-MM-DD.log`.
- SQLite com modo WAL, timeout de 5 s e sem pool de conexões (evita “database is locked” e arquivos presos).
- Migração automática de bancos anteriores (novas colunas e preenchimento do status de confirmação já existente).

### Mensagens e cadastro
- Valores e datas nas mensagens do WhatsApp sempre em pt-BR (`1.234,56`), mesmo com o Windows em outro idioma.
- Validação de telefone/WhatsApp (DDD + 10 ou 11 dígitos) ao salvar o cliente e antes de abrir o `wa.me`.
- `{nome}` também usa o primeiro nome na confirmação de pagamento.

### Documentação
- README, manual de uso, arquitetura e este changelog atualizados.

## [1.0.8] — 2026-12-16
- Novo ícone (gráfico de barras com check), aplicado ao executável, à janela e ao cabeçalho da sidebar.
- Executável distribuído como `Controle de Vendas.exe`.

## [1.0.7] — 2026-12-16
- Redesign visual completo: sidebar verde-escura com ícones, cards arredondados, dashboard com tendência, clientes em duas colunas com avatar/status/paginação, vendas com barra de progresso, pagamentos com botões de forma, avisos com seleção em massa e prévia, relatórios com gráfico de barras e configurações com toggle/chips.
- Correção do erro de abertura causado pela coluna de seleção em Avisos.
