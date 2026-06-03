module Webhook.Api.Program

open System
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Hosting
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.DependencyInjection
open Giraffe
open Webhook.Core.Types
open Webhook.Core.Validation
open Webhook.Core.Gateway
open Webhook.Core.Database

let private readToken (ctx: HttpContext) : string option =
    match ctx.Request.Headers.TryGetValue("X-Webhook-Token") with
    | true, values -> Some (string values)
    | _ -> None

let private tryReadPayload (ctx: HttpContext) : Async<WebhookPayload option> =
    async {
        try
            let! payload = ctx.BindJsonAsync<WebhookPayload>() |> Async.AwaitTask
            let hasAnyField =
                not (String.IsNullOrWhiteSpace(payload.TransactionId))
                || not (String.IsNullOrWhiteSpace(payload.Event))
                || not (String.IsNullOrWhiteSpace(payload.Amount))
            if hasAnyField then return Some payload
            else return None
        with _ ->
            return None
    }

let webhookHandler : HttpHandler =
    fun next ctx ->
        task {
            let token = readToken ctx
            let! payloadOpt = tryReadPayload ctx

            let result = runPipeline token payloadOpt isConfirmed

            match result with
            | Invalid InvalidToken ->
                return! (setStatusCode 403 >=> json {| status = "cancelled"; reason = "invalid token" |}) next ctx

            | Invalid EmptyPayload ->
                return! (setStatusCode 400 >=> json {| status = "cancelled"; reason = "invalid payload" |}) next ctx

            | Invalid MissingTransactionId ->
                return! (setStatusCode 400 >=> json {| status = "cancelled"; reason = "missing field: transaction_id" |}) next ctx

            | Invalid (MissingField field) ->
                let txId = payloadOpt |> Option.map (fun p -> p.TransactionId) |> Option.defaultValue ""
                if not (String.IsNullOrWhiteSpace(txId)) then
                    do! cancelTransaction txId
                return! (setStatusCode 400 >=> json {| status = "cancelled"; reason = $"missing field: {field}" |}) next ctx

            | Invalid (DuplicateTransaction txId) ->
                do! cancelTransaction txId
                return! (setStatusCode 400 >=> json {| status = "cancelled"; transaction_id = txId; reason = "transaction duplicated" |}) next ctx

            | Invalid (AmountMismatch txId) ->
                do! cancelTransaction txId
                return! (setStatusCode 400 >=> json {| status = "cancelled"; transaction_id = txId; reason = "mismatch" |}) next ctx

            | Valid payload ->
                saveTransaction payload
                do! confirmTransaction payload.TransactionId
                return! (setStatusCode 200 >=> json {| status = "confirmed"; transaction_id = payload.TransactionId |}) next ctx
        }

let webApp : HttpHandler =
    choose [
        POST >=> route "/webhook" >=> webhookHandler
        RequestErrors.NOT_FOUND "Not found"
    ]

[<EntryPoint>]
let main _args =
    initialize ()

    let builder = WebApplication.CreateBuilder()

    builder.Services.AddGiraffe() |> ignore

    builder.WebHost.ConfigureKestrel(fun opts ->
        opts.ListenLocalhost(5000)
        opts.ListenLocalhost(5443, fun listenOpts ->
            listenOpts.UseHttps() |> ignore
        )
    ) |> ignore

    let app = builder.Build()

    app.UseGiraffe(webApp)

    app.Run()
    0
