module rec Logger

open Domain
open Domain.Account
open Domain.EdgeTypes


let logRetentionLimit = 100

let writeLog (state: IUserAccountState) logLevel message =
    let newLog = { Message = message; Level = logLevel }
    state.Logs.AddFirst(newLog) |> ignore

    if state.Logs.Count > logRetentionLimit then
        state.Logs.RemoveLast()

let log state logLevel (object: obj) =
    let logMessage =
        match object with
        | :? string as str -> str
        | :? DomainCommand as command -> $"Command: {command.ToString()} started processing"
        | :? DomainEvent as event -> $"Event: {event.ToString()} was produced"
        | _ -> object.ToString()

    writeLog state logLevel logMessage
