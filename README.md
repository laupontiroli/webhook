# Webhook de Pagamento — F#

Serviço HTTP/HTTPS que recebe notificações de pagamento de um gateway e processa as transações de forma segura, usando **Programação Funcional** em F#.

## Arquitetura

```
webhook/
├── webhook.slnx
└── src/
    ├── Webhook.Core/          # classlib — lógica pura de domínio
    │   ├── Types.fs           # tipos discriminados (WebhookPayload, ValidationResult)
    │   ├── Validation.fs      # pipeline de validação com funções puras e Result<T,E>
    │   ├── Gateway.fs         # chamadas HTTP ao gateway (confirmar/cancelar)
    │   └── Database.fs        # persistência em SQLite
    └── Webhook.Api/           # servidor web (Giraffe + ASP.NET Core)
        └── Program.fs         # rota POST /webhook, HTTPS em :5443
```

### Por que Programação Funcional?

| Conceito | Onde é aplicado |
|---|---|
| **Funções puras** | Toda lógica de validação em `Validation.fs` é sem efeitos colaterais |
| **Tipos discriminados (DU)** | `ValidationResult<'a>` e `ValidationError` expressam estados sem null |
| **Bind / Railway-oriented** | `runPipeline` encadeia validações com `bind`, parando no primeiro erro |
| **Imutabilidade** | `WebhookPayload` é um record imutável |
| **Pipeline operator** | `\|>` compõe as etapas de validação de forma legível |

## Funcionalidades

- **Autenticação por token** — valida o header `X-Webhook-Token`
- **Validação de payload** — verifica campos obrigatórios (`event`, `transaction_id`, `amount`, `currency`, `timestamp`)
- **Idempotência** — rejeita transações duplicadas
- **Validação de valor** — aceita apenas pagamentos de R$ 49,90 em BRL
- **Confirmação/Cancelamento** — notifica o gateway via POST em `/confirmar` ou `/cancelar`
- **Persistência em SQLite** — transações confirmadas são gravadas em `webhook.db`
- **HTTPS** — servidor disponível em `https://localhost:5443`

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Python 3 + `pip` (apenas para rodar os testes)

## Instalação e execução

```bash
# Clone o repositório
git clone <url-do-repo>
cd webhook

# Restaurar dependências e buildar
dotnet build webhook.slnx

# Executar o servidor
dotnet run --project src/Webhook.Api/Webhook.Api.fsproj
```

O serviço sobe em:
- **HTTP** → `http://localhost:5000`
- **HTTPS** → `https://localhost:5443`

## Testando

Instale as dependências Python:

```bash
pip install fastapi uvicorn requests
```

Com o servidor rodando, execute em outro terminal:

```bash
python test_webhook.py
```

Saída esperada:

```
1. Webhook test "Token Inválido": ok
2. Webhook test "Payload Vazio": ok
3. Webhook test "Campos Ausentes": ok
4. Webhook test "Fluxo Correto": ok
5. Webhook test "Transação Duplicada": ok
6. Webhook test "Amount Incorreto": ok
6/6 tests completed.
```

## Endpoint

### `POST /webhook`

**Headers obrigatórios:**
```
Content-Type: application/json
X-Webhook-Token: meu-token-secreto
```

**Payload:**
```json
{
  "event": "payment_success",
  "transaction_id": "abc123",
  "amount": "49.90",
  "currency": "BRL",
  "timestamp": "2025-05-11T16:00:00Z"
}
```

**Respostas:**

| Situação | Status | Body |
|---|---|---|
| Transação confirmada | `200` | `{ "status": "confirmed", "transaction_id": "..." }` |
| Token inválido | `403` | `{ "status": "cancelled", "reason": "invalid token" }` |
| Payload vazio/inválido | `400` | `{ "status": "cancelled", "reason": "invalid payload" }` |
| Campo faltando | `400` | `{ "status": "cancelled", "reason": "missing field: X" }` |
| Transação duplicada | `400` | `{ "status": "cancelled", "reason": "transaction duplicated" }` |
| Valor incorreto | `400` | `{ "status": "cancelled", "reason": "mismatch" }` |

## Tecnologias

- **F#** — linguagem funcional principal
- **Giraffe 8** — framework web funcional para F#
- **ASP.NET Core 10** — servidor HTTP/HTTPS subjacente
- **SQLite** (via `Microsoft.Data.Sqlite`) — persistência local
- **dotnet dev-certs** — certificado HTTPS de desenvolvimento
