module IslbFunctions

open System.Collections.Generic

type ResultBuilder() =
    member x.Bind<'T, 'U, 'E>(result: Result<'T, 'E>, f: 'T -> Result<'U, 'E>) =
        match result with
        | Ok value -> f value
        | Error err -> Error err

    member x.Return<'T, 'E>(value: 'T) : Result<'T, 'E> = Ok value

    member x.ReturnFrom<'T, 'E>(result: Result<'T, 'E>) : Result<'T, 'E> = result

    member x.Zero<'E>() : Result<unit, 'E> = Error(Unchecked.defaultof<'E>) // or specify an appropriate error value
  
    member x.Combine<'T, 'U, 'E>(result1: Result<'T, 'E>, result2: Result<'U, 'E>) : Result<'T * 'U, 'E> =
        match result1, result2 with
        | Ok value1, Ok value2 -> Ok (value1, value2)
        | Error err, _ -> Error err
        | _, Error err -> Error err

let result = ResultBuilder()



let tryGetValue<'Key, 'Value> (key: 'Key) (dict: Dictionary<'Key, 'Value>) : Option<'Value> =
    let mutable value = Unchecked.defaultof<'Value>
    if dict.TryGetValue(key, &value) then Some value else None


let rec applyFunctionOrError startValue f opts  =
        match opts with
        | Ok x :: tail -> 
            match applyFunctionOrError startValue f tail with 
            | Ok y -> Ok (f x y)
            | Error e -> Error e
        | Error e :: tail  -> Error e
        | []  -> Ok startValue


let rec applyFunctionOrErrorSeq startValue f opts =
        match Seq.tryHead opts with
        | Some (Ok x) ->
            let tail = Seq.skip 1 opts
            match applyFunctionOrErrorSeq startValue f tail with
            | Ok y -> Ok (f x y)
            | Error e -> Error e
        | Some (Error e) -> Error e
        | None -> Ok startValue


let rec applyFunctionOrErrorSeq' startValue f opts =
    match Seq.tryHead opts with
    | Some x ->
        let tail = Seq.skip 1 opts
        let result = applyFunctionOrErrorSeq' startValue f tail
        f x result
    | None -> startValue
