module Handler

open DomainInfra

let private dump2 f =
    fun state ->
        let res = f state
        printfn "%A" res
        res

let private defaultHandler () =
    fun x y ->
        let ac = AccountClaims.AccountClaims()
        printfn "%A" x
        dump2 (CommandHandler((fun a -> ()),  ac).Handle x) y



let handler = defaultHandler
