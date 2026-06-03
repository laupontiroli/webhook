module Webhook.Core.Validation

open Types

let secretToken = "meu-token-secreto"
let expectedAmount = "49.90"
let expectedCurrency = "BRL"

let validateToken (token: string option) : ValidationResult<string> =
    match token with
    | Some t when t = secretToken -> Valid t
    | _ -> Invalid InvalidToken

let validatePayloadExists (payload: WebhookPayload option) : ValidationResult<WebhookPayload> =
    match payload with
    | Some p -> Valid p
    | None -> Invalid EmptyPayload

let validateTransactionId (payload: WebhookPayload) : ValidationResult<WebhookPayload> =
    if System.String.IsNullOrWhiteSpace(payload.TransactionId) then
        Invalid MissingTransactionId
    else
        Valid payload

let validateRequiredFields (payload: WebhookPayload) : ValidationResult<WebhookPayload> =
    let requiredFields = [
        "event", payload.Event
        "amount", payload.Amount
        "currency", payload.Currency
        "timestamp", payload.Timestamp
    ]
    let missingField =
        requiredFields
        |> List.tryFind (fun (_, v) -> System.String.IsNullOrWhiteSpace(v))
        |> Option.map fst
    match missingField with
    | Some field -> Invalid (MissingField field)
    | None -> Valid payload

let validateNotDuplicate (isConfirmed: string -> bool) (payload: WebhookPayload) : ValidationResult<WebhookPayload> =
    if isConfirmed payload.TransactionId then
        Invalid (DuplicateTransaction payload.TransactionId)
    else
        Valid payload

let validateOrder (payload: WebhookPayload) : ValidationResult<WebhookPayload> =
    if payload.Amount = expectedAmount && payload.Currency = expectedCurrency then
        Valid payload
    else
        Invalid (AmountMismatch payload.TransactionId)

let bind (f: 'a -> ValidationResult<'b>) (result: ValidationResult<'a>) : ValidationResult<'b> =
    match result with
    | Invalid e -> Invalid e
    | Valid v -> f v

let runPipeline
    (token: string option)
    (payload: WebhookPayload option)
    (isConfirmed: string -> bool)
    : ValidationResult<WebhookPayload> =
    validateToken token
    |> bind (fun _ -> validatePayloadExists payload)
    |> bind validateTransactionId
    |> bind validateRequiredFields
    |> bind (validateNotDuplicate isConfirmed)
    |> bind validateOrder
