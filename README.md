# Controle de Clientes — Fiado / Crediário (Windows)

Aplicativo desktop para Windows 10/11 para pequenos comerciantes e autônomos controlarem clientes, vendas a prazo, parcelamentos, pagamentos, saldos devedores, alertas de vencimento e lembretes de WhatsApp.

**Escopo do MVP (decidido):** uso em **1 PC**, banco **SQLite local**, WhatsApp por **link `wa.me` (1 clique)**, planilha **Excel espelho no OneDrive**, **sem login**, com **backup automático local**.

---

## Funcionalidades

- **Clientes:** nome, CPF (opcional), telefone/WhatsApp com DDD, endereço, e-mail, busca por nome/telefone/CPF e saldo devedor.
- **Vendas/dívidas:** produto/serviço, valor total, entrada, data, forma combinada, nº de parcelas e 1º vencimento. As parcelas são mensais, sempre no mesmo dia do 1º vencimento, e são geradas automaticamente.
  - Exemplo: dívida de R$ 5.000,00 em 10 parcelas mensais de R$ 500,00.
- **Pagamentos:** registro por venda (data, valor, forma), baixa automática das parcelas mais antigas (FIFO), suporte a pagamento parcial e recálculo de saldo a cada lançamento.
- **Avisos internos:** dashboard com total a receber, total vencido, próximos vencimentos, recebido no mês, clientes inadimplentes e parcelas vencidas/atrasadas.
- **WhatsApp (wa.me):** abre a conversa com mensagem personalizada preenchida (nome, produto, nº da parcela, valor, vencimento e saldo). Você confere e clica em **Enviar**. Histórico de avisos é registrado.
- **Excel espelho:** regenera automaticamente um `.xlsx` (apontável para uma pasta do OneDrive) com as abas **Clientes**, **VendasParcelas** e **Pagamentos**.
- **Relatórios:** saldos por cliente, pagamentos por período e histórico de avisos; exportação em Excel.
- **Backup:** cópia diária automática do banco SQLite (mantém os últimos 30) + botão de backup manual.

## WhatsApp: opções analisadas e recomendação

| Opção | Como funciona | Custo | Automação | Risco | Complexidade |
|---|---|---|---|---|---|
| **a) API oficial** (Meta / Z-API / Twilio etc.) | Envio programático por provedor, templates aprovados | Pago (por conversa/mês) | Totalmente automático | Baixo — dentro dos Termos | Alta: conta, número Business, templates aprovados |
| **b) Não oficial** (`whatsapp-web.js` etc.) | Automatiza o WhatsApp Web com sessão/QR em um celular | Grátis | Automático enquanto a sessão vive | **Alto:** pode violar os Termos e o número pode ser bloqueado | Média: manter sessão conectada |
| **c) Link `wa.me` (escolhida no MVP)** | Gera `https://wa.me/<telefone>?text=<mensagem>` e abre o WhatsApp | **Grátis** | 1 clique manual para enviar | **Nenhum** | **Baixa** para usuário não técnico |

**Recomendação:** começar pela **opção (c)** — custo zero, sem risco de bloqueio e configuração mínima — mantendo uma camada própria de mensagens (`WhatsAppHelper`) para trocar depois para a opção (a) se o volume justificar o custo, sem reescrever o app. Os textos são editáveis em **Configurações → Modelo de mensagem**, com os tipos `antes_vencimento`, `dia_vencimento`, `vencido` e `confirmacao_pagamento`.

## Arquitetura e tecnologias

- **C# / .NET 8 + Windows Forms:** app desktop Windows nativo, instalável, com notificações/alertas na própria interface e baixo custo de distribuição. WPF também seria viável; WinForms foi escolhido pela simplicidade de manutenção para este escopo.
- **SQLite** (`Microsoft.Data.Sqlite`): banco local em `%LOCALAPPDATA%\CrediFacil\credifacil.db`, fonte única da verdade. Adequado para 1 PC; para vários PCs seria necessária migração para banco em rede/nuvem.
- **ClosedXML:** geração do Excel espelho e dos relatórios, sem depender do Excel instalado.
- **Agendador interno:** na abertura e de hora em hora, o app verifica backup diário e atualiza alertas/dashboard enquanto estiver aberto. Com o app fechado, não há disparo automático (para isso, a automação real exigiria a opção 5a/oficial ou um serviço sempre ligado).

### Estrutura do banco de dados

| Tabela | Campos principais |
|---|---|
| `clientes` | `id`, `nome`, `cpf`, `telefone`, `endereco`, `email`, `observacao`, `criado_em` |
| `vendas` | `id`, `cliente_id`, `produto`, `valor_total`, `entrada`, `data_venda`, `forma_pagamento`, `num_parcelas`, `primeira_vencimento`, `observacao` |
| `parcelas` | `id`, `venda_id`, `numero`, `vencimento`, `valor`, `valor_pago` |
| `pagamentos` | `id`, `venda_id`, `cliente_id`, `data_pagamento`, `valor`, `forma`, `observacao` |
| `pagamento_alocacoes` | `id`, `pagamento_id`, `parcela_id`, `valor` (baixa FIFO das parcelas) |
| `templates` | `tipo`, `texto` |
| `registro_avisos` | `id`, `cliente_id`, `parcela_id`, `tipo`, `canal` (`wa.me`), `mensagem`, `criado_em` |
| `config` | `chave`, `valor` (dias de alerta, caminho do Excel, pasta de backup etc.) |

Saldo devedor = soma de `parcelas.valor - parcelas.valor_pago` (calculado, nunca digitado).

### Excel (OneDrive) e sincronização

O SQLite é a fonte; o Excel é um **espelho somente de leitura gerado pelo app**, com as abas `Clientes`, `VendasParcelas` e `Pagamentos`. Ele é regenerado após cada cadastro/pagamento e pode ser apontado para uma pasta sincronizada pelo OneDrive (**Configurações → Planilha Excel**). Edições feitas manualmente na planilha **não** voltam para o banco no MVP — essa sincronização bidirecional foi adiada para evitar conflitos e exigir credenciais Microsoft Graph.

## Como instalar e executar

Pré-requisitos (Windows 10/11):

1. [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0) (para compilar) **ou** apenas o runtime, se usar a publicação abaixo.
2. Opcional: Excel apenas para abrir relatórios (o app gera o arquivo sem o Excel instalado).

```powershell
# Executar em desenvolvimento
dotnet run --project CrediFacil.csproj

# Publicar um executável único para distribuir
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Depois, execute `publish\ControleDeClientes.exe`.

## Manual básico de uso

1. **Clientes:** cadastre nome e WhatsApp (com DDD). Busque pela caixa de busca.
2. **Vendas/Dívidas:** selecione o cliente, produto, valor total, entrada, nº de parcelas e 1º vencimento (as próximas vencem no mesmo dia todo mês) → **Salvar venda e gerar parcelas**.
3. **Pagamentos:** escolha a venda com saldo, informe data/valor/forma → **Registrar pagamento**. O saldo e as parcelas são atualizados na hora.
4. **Avisos/WhatsApp:** filtre vencidos/próximos, selecione a parcela e clique em **Abrir WhatsApp** — confira a mensagem e clique em Enviar no WhatsApp. Para pagamento recebido, use **Enviar confirmação** em Pagamentos.
5. **Configurações:** ajuste a pasta do Excel (OneDrive), pasta de backup, dias de alerta e os textos das mensagens.
6. **Relatórios:** escolha o período, atualize a tela e exporte em Excel quando precisar.

Detalhes em [`docs/ARQUITETURA.md`](docs/ARQUITETURA.md) e [`docs/MANUAL_USO.md`](docs/MANUAL_USO.md).

## Estrutura do repositório

```text
.
├── CrediFacil.csproj
├── Program.cs
├── MainForm.cs        # interface (dashboard, clientes, vendas, pagamentos, avisos, relatórios, config)
├── Database.cs        # SQLite: schema, CRUD, parcelas, pagamentos FIFO, saldos, backup
├── Models.cs
├── Services.cs        # WhatsApp wa.me + Excel espelho/relatórios (ClosedXML)
├── app.manifest
├── README.md
└── docs/
    ├── ARQUITETURA.md
    └── MANUAL_USO.md
```

## Limitações conhecidas do MVP

- Uso em 1 PC; sem login/multiusuário.
- WhatsApp exige 1 clique manual por mensagem (wa.me).
- Excel é espelho de leitura (sem importação de volta).
- Alertas automáticos só com o app aberto/a partir da abertura; sem serviço em segundo plano.
- Exportação em Excel (PDF não incluído no MVP).

## Licença

MIT — veja [`LICENSE`](LICENSE).
