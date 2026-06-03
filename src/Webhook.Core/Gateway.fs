module Webhook.Core.Gateway

open System.Net.Http
open System.Text
open System.Text.Json

let private gatewayUrl = "http://127.0.0.1:5001"

let private httpClient = new HttpClient()

let private postJson (url: string) (transactionId: string) =
    async {
        let body = JsonSerializer.Serialize({| transaction_id = transactionId |})
        let content = new StringContent(body, Encoding.UTF8, "application/json")
        try
            let! _ = httpClient.PostAsync(url, content) |> Async.AwaitTask
            ()
        with _ -> ()
    }

let confirmTransaction (transactionId: string) =
    postJson $"{gatewayUrl}/confirmar" transactionId

let cancelTransaction (transactionId: string) =
    postJson $"{gatewayUrl}/cancelar" transactionId
