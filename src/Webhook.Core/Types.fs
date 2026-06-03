module Webhook.Core.Types

open System.Text.Json.Serialization

[<CLIMutable>]
type WebhookPayload = {
    [<JsonPropertyName("event")>]
    Event: string
    [<JsonPropertyName("transaction_id")>]
    TransactionId: string
    [<JsonPropertyName("amount")>]
    Amount: string
    [<JsonPropertyName("currency")>]
    Currency: string
    [<JsonPropertyName("timestamp")>]
    Timestamp: string
}

type ValidationError =
    | InvalidToken
    | EmptyPayload
    | MissingTransactionId
    | MissingField of string
    | DuplicateTransaction of string
    | AmountMismatch of string

type ValidationResult<'a> =
    | Valid of 'a
    | Invalid of ValidationError
