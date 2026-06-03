module Webhook.Core.Database

open Microsoft.Data.Sqlite
open Types

let private connectionString = "Data Source=webhook.db"

let initialize () =
    use conn = new SqliteConnection(connectionString)
    conn.Open()
    let cmd = conn.CreateCommand()
    cmd.CommandText <- """
        CREATE TABLE IF NOT EXISTS transactions (
            transaction_id TEXT PRIMARY KEY,
            event          TEXT NOT NULL,
            amount         TEXT NOT NULL,
            currency       TEXT NOT NULL,
            timestamp      TEXT NOT NULL,
            confirmed_at   TEXT NOT NULL
        )
    """
    cmd.ExecuteNonQuery() |> ignore

let isConfirmed (transactionId: string) : bool =
    use conn = new SqliteConnection(connectionString)
    conn.Open()
    let cmd = conn.CreateCommand()
    cmd.CommandText <- "SELECT COUNT(1) FROM transactions WHERE transaction_id = @id"
    cmd.Parameters.AddWithValue("@id", transactionId) |> ignore
    let count = cmd.ExecuteScalar() :?> int64
    count > 0L

let saveTransaction (payload: WebhookPayload) : unit =
    use conn = new SqliteConnection(connectionString)
    conn.Open()
    let cmd = conn.CreateCommand()
    cmd.CommandText <- """
        INSERT OR IGNORE INTO transactions (transaction_id, event, amount, currency, timestamp, confirmed_at)
        VALUES (@id, @event, @amount, @currency, @ts, @confirmedAt)
    """
    cmd.Parameters.AddWithValue("@id", payload.TransactionId) |> ignore
    cmd.Parameters.AddWithValue("@event", payload.Event) |> ignore
    cmd.Parameters.AddWithValue("@amount", payload.Amount) |> ignore
    cmd.Parameters.AddWithValue("@currency", payload.Currency) |> ignore
    cmd.Parameters.AddWithValue("@ts", payload.Timestamp) |> ignore
    cmd.Parameters.AddWithValue("@confirmedAt", System.DateTime.UtcNow.ToString("o")) |> ignore
    cmd.ExecuteNonQuery() |> ignore
