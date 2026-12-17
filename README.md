# Controle de Vendas — Fiado / Crediário (Windows)

Aplicativo desktop para Windows 10/11 para pequenos comerciantes e autônomos controlarem clientes, vendas a prazo, parcelamentos, pagamentos, saldos devedores, alertas de vencimento e lembretes de WhatsApp.

**Escopo (decidido):** uso em **1 PC**, banco **SQLite local**, WhatsApp por **link `wa.me` (1 clique)**, planilha **Excel espelho no OneDrive**, **sem login**, com **backup automático local** e **restauração pelo próprio app**.

> O executável se chama **`Controle de Vendas.exe`**. A pasta de dados continua sendo `%LOCALAPPDATA%\CrediFacil` para preservar os dados de quem já usava as versões anteriores. O nome do repositório no GitHub (`controle-de-clientes`) também foi mantido por compatibilidade dos links.

---

## Funcionalidades

- **Clientes:** nome, telefone/WhatsApp com DDD (validado: 10 ou 11 dígitos), endereço, e-mail, busca por nome/telefone, avatar com iniciais, status (Em dia / Atrasado / Vence em breve / Quitado), saldo devedor e paginação.
- **Vendas/dívidas:** produto/serviço, valor total, entrada, data, forma combinada, observação, nº de parcelas e 1º vencimento. As parcelas são **mensais, sempre no mesmo dia do 1º vencimento** (dia 31 vira o último dia do mês quando necessário) e são geradas automaticamente.
  - **Editar venda:** permitido enquanto a venda ainda não tem pagamentos; as parcelas são recalculadas.
  - **Excluir/cancelar venda:** venda sem pagamentos é excluída; venda que já tem pagamentos é **cancelada** (situação “Cancelada”), deixa de contar como saldo a receber e **preserva todo o histórico de pagamentos**.
  - Exemplo: dívida de R$ 5.000,00 em 10 parcelas mensais de R$ 500,00.
- **Pagamentos:** registro por venda (data, valor, forma em botões: Dinheiro/Pix/Cartão/Boleto/Outro), baixa automática das parcelas mais antigas (FIFO), suporte a pagamento parcial e recálculo de saldo a cada lançamento. O status de confirmação (**Confirmado / Aviso pendente**) fica gravado no próprio pagamento, e a confirmação no WhatsApp pode ser reenviada para qualquer pagamento selecionado no histórico.
- **Dashboard:** total a receber, total vencido, próximos vencimentos, recebido no mês (com tendência ↑/↓ vs. mês anterior), clientes inadimplentes e próximos vencimentos.
- **Avisos/WhatsApp:** filtros por parcela (todos, vencidos, próximos), seleção em massa por checkbox, prévia da mensagem em balão de chat e abertura do `wa.me` com o texto pronto (primeiro nome do cliente, produto, nº da parcela, valor, vencimento e saldo). Histórico de avisos registrado.
- **Excel espelho:** regenera automaticamente um `.xlsx` (apontável para uma pasta do OneDrive) com as abas **Clientes**, **VendasParcelas** (inclui situação “Cancelada”) e **Pagamentos**.
- **Relatórios:** cards de resumo, gráfico de recebimentos por semana, saldos por cliente, pagamentos por período e histórico de avisos; exportação em Excel.
- **Backup e restauração:** backup diário automático ao abrir, backup manual e **backup consistente** (usa o backup nativo do SQLite, seguro mesmo com o app aberto), mantendo os últimos 30. Em **Configurações → Restaurar backup…** é possível voltar a qualquer backup: o app valida o arquivo, salva antes uma cópia do estado atual e restaura sem precisar fechar nada.
- **Robustez:** instância única (não abre duas cópias ao mesmo tempo), conexão SQLite com timeout e modo WAL, e registro de erros inesperados em `%LOCALAPPDATA%\CrediFacil\logs\erros-AAAA-MM-DD.log`.

## WhatsApp: opções analisadas e recomendação

| Opção | Como funciona | Custo | Automação | Risco | Complexidade |
|---|---|---|---|---|---|
| **a) API oficial** (Meta / Z-API / Twilio etc.) | Envio programático por provedor, templates aprovados | Pago (por conversa/mês) | Totalmente automático | Baixo — dentro dos Termos | Alta: conta, número Business, templates aprovados |
| **b) Não oficial** (`whatsapp-web.js` etc.) | Automatiza o WhatsApp Web com sessão/QR em um celular | Grátis | Automático enquanto a sessão vive | **Alto:** pode violar os Termos e o número pode ser bloqueado | Média: manter sessão conectada |
| **c) Link `wa.me` (escolhida)** | Gera `https://wa.me/<telefone>?text=<mensagem>` e abre o WhatsApp | **Grátis** | 1 clique manual para enviar | **Nenhum** | **Baixa** para usuário não técnico |

**Recomendação:** manter a **opção (c)** — custo zero, sem risco de bloqueio e configuração mínima — com a camada `WhatsAppHelper` isolada para trocar depois para a opção (a) se o volume justificar o custo. Os textos são editáveis em **Configurações → Modelo de mensagem**, com os tipos `antes_vencimento`, `dia_vencimento`, `vencido` e `confirmacao_pagamento`. Telefones inválidos são bloqueados com aviso antes de abrir o link. Os valores nas mensagens são sempre formatados em pt-BR (`1.234,56`), independentemente do idioma do Windows.

## Arquitetura e tecnologias

- **C# / .NET 8 + Windows Forms:** app desktop Windows nativo, executável único, com baixo custo de distribuição.
- **SQLite** (`Microsoft.Data.Sqlite`, modo WAL, `Foreign Keys=True`, timeout 5 s, sem pool de conexões): banco local em `%LOCALAPPDATA%\CrediFacil\credifacil.db`, fonte única da verdade. Adequado para 1 PC; para vários PCs seria necessária migração para banco em rede/nuvem.
- **ClosedXML:** geração do Excel espelho e dos relatórios, sem depender do Excel instalado.
- **Agendador interno:** na abertura e de hora em hora, o app verifica backup diário e atualiza alertas/dashboard enquanto estiver aberto. Com o app fechado, não há disparo automático.
- **Instância única e log:** um `Mutex` por sessão do Windows impede duas cópias; exceções não tratadas são capturadas e gravadas em log em vez de fechar o app com erro.

### Estrutura do banco de dados

| Tabela | Campos principais |
|---|---|
| `clientes` | `id`, `nome`, `telefone`, `endereco`, `email`, `observacao`, `criado_em` |
| `vendas` | `id`, `cliente_id`, `produto`, `valor_total`, `entrada`, `data_venda`, `forma_pagamento`, `num_parcelas`, `primeira_vencimento`, `observacao`, `status` (`Ativa`/`Cancelada`) |
| `parcelas` | `id`, `venda_id`, `numero`, `vencimento`, `valor`, `valor_pago` |
| `pagamentos` | `id`, `venda_id`, `cliente_id`, `data_pagamento`, `valor`, `forma`, `observacao`, `confirmado_em` |
| `pagamento_alocacoes` | `id`, `pagamento_id`, `parcela_id`, `valor` (baixa FIFO das parcelas) |
| `templates` | `tipo`, `texto` |
| `registro_avisos` | `id`, `cliente_id`, `parcela_id`, `tipo`, `canal` (`wa.me`), `mensagem`, `criado_em` |
| `config` | `chave`, `valor` (dias de alerta, caminho do Excel, pasta de backup etc.) |

Saldo devedor = soma de `parcelas.valor - parcelas.valor_pago` das vendas **não canceladas** (calculado, nunca digitado). Bancos criados em versões anteriores são migrados automaticamente ao abrir (colunas `vendas.status` e `pagamentos.confirmado_em`).

### Excel (OneDrive) e sincronização

O SQLite é a fonte; o Excel é um **espelho somente de leitura gerado pelo app**, com as abas `Clientes`, `VendasParcelas` e `Pagamentos`. Ele é regenerado após cada cadastro/pagamento e pode ser apontado para uma pasta sincronizada pelo OneDrive (**Configurações → Planilha Excel**). Edições feitas manualmente na planilha **não** voltam para o banco — essa sincronização bidirecional foi adiada para evitar conflitos e exigir credenciais Microsoft Graph.

### Backup e restauração

- O backup usa `BackupDatabase` (API de backup online do SQLite), gerando um arquivo `.db` consistente mesmo com o app aberto; são mantidos os 30 mais recentes (`credifacil-backup-AAAA-MMDD-HHMMSS.db`).
- **Restaurar:** Configurações → **Restaurar backup** → escolha o arquivo. O app confere integridade e tabelas esperadas, salva uma cópia de segurança do estado atual (`credifacil-antes-de-restaurar-*.db`), consolida o WAL e substitui o banco. Se o arquivo não for um backup válido, nada é alterado.

## Como instalar e executar

Pré-requisitos (Windows 10/11):

1. [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0) (para compilar).
2. Opcional: Excel apenas para abrir relatórios (o app gera o arquivo sem o Excel instalado).

```powershell
# Executar em desenvolvimento
dotnet run --project CrediFacil.csproj

# Publicar um executável único para distribuir
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -p:ContinuousIntegrationBuild=true -o publish
```

Depois, execute `publish\ControleDeVendas.exe` (na Área de Trabalho ele aparece como **`Controle de Vendas.exe`**).

## Manual básico de uso

1. **Clientes:** cadastre nome e WhatsApp com DDD (a busca filtra a lista). Clique numa linha para editar.
2. **Vendas/Dívidas:** selecione o cliente, produto, valor total, entrada, nº de parcelas e 1º vencimento (as próximas vencem no mesmo dia todo mês) → **Salvar venda**. Use **Editar venda** (vendas sem pagamentos) ou **Excluir venda** (com pagamentos, ela é cancelada preservando o histórico).
3. **Pagamentos:** escolha a venda com saldo, informe data/valor/forma → **Registrar pagamento**. O saldo e as parcelas são atualizados na hora. Selecione um pagamento no histórico e clique em **Enviar confirmação no WhatsApp**.
4. **Avisos/WhatsApp:** filtre vencidos/próximos, marque uma ou várias parcelas e clique em **Abrir WhatsApp dos selecionados** — confira a mensagem e clique em Enviar no WhatsApp.
5. **Configurações:** ajuste a pasta do Excel (OneDrive), pasta de backup, dias de alerta, alertas ligados/desligados e os textos das mensagens; use **Restaurar backup** quando precisar.
6. **Relatórios:** escolha o período, atualize a tela e exporte em Excel quando precisar; faça backup manual em **Fazer backup agora**.

Detalhes em [`docs/MANUAL_USO.md`](docs/MANUAL_USO.md) e [`docs/ARQUITETURA.md`](docs/ARQUITETURA.md). Histórico em [`CHANGELOG.md`](CHANGELOG.md).

## Estrutura do repositório

```text
.
├── CrediFacil.csproj      # projeto (.NET 8 WinForms; gera ControleDeVendas.exe)
├── Program.cs             # instância única, tratamento global de erros e log
├── MainForm.cs            # interface (dashboard, clientes, vendas, pagamentos, avisos, relatórios, config)
├── Database.cs            # SQLite: schema/migrações, CRUD, parcelas, pagamentos FIFO, saldos, backup/restauração
├── Models.cs
├── Services.cs            # WhatsApp wa.me (validação de telefone e cultura pt-BR) + Excel espelho/relatórios
├── app.ico                # ícone do app
├── app.manifest
├── README.md
├── CHANGELOG.md
├── LICENSE
└── docs/
    ├── ARQUITETURA.md
    └── MANUAL_USO.md
```

## Limitações conhecidas

- Uso em 1 PC; sem login/multiusuário.
- WhatsApp exige 1 clique manual por mensagem (wa.me).
- Excel é espelho de leitura (sem importação de volta).
- Alertas automáticos só com o app aberto/a partir da abertura; sem serviço em segundo plano.
- Exportação em Excel (PDF não incluído).
- Edição de venda apenas enquanto não há pagamentos; depois disso, cancele e lance outra.
- O executável não é assinado digitalmente: o Windows pode exibir o aviso do SmartScreen (“Mais informações → Executar assim mesmo”).

## Licença

MIT — veja [`LICENSE`](LICENSE).
