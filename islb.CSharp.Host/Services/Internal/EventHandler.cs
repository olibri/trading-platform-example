using Domain;
using islb.CSharp.Host.Services.External.Exchanges;
using static Domain.DomainTypes;
using static DomainInfra;
using Result = Microsoft.FSharp.Core.FSharpResult<Domain.EdgeTypes.DomainEvent, Domain.Errors.DomainError>;
namespace islb.CSharp.Host.Services.Internal;

//type EventHandler(exchangeParam: IExchange, accountClaims: AccountClaims) =
//    let handleEvent event =
//        match event with
//        | Ok (DomainEvent.AccountEvent(accountId, accountEvent)) ->
//            match accountEvent with
//            | Domain.Account.Event.OrderCreated os ->
//                exchangeParam.PlaceOrder(os, accountId) |> ignore
//                accountClaims.Claim(accountId, [| (Utils.toTBDAsset os) |])
//                |> ignore                
//            //| Domain.Account.Event.AccountReady ar ->
//            //    exchangeParam.UpdateExternalOrders(ar.OrdersToRefresh, accountId) |> ignore
//            | _ -> ()
        
//        | Error DomainError.NotImplemented -> ()
//        | _ -> ()

//    member _.Handle = handleEvent

public sealed class EventHandler(IGrainFactory grainFactory, IFinalExchange exchange, AccountClaims.AccountClaims claims)
{
    public void Handle(Result domainEventResult)
    {
        if (domainEventResult.IsError)
        {
            //throw new NotImplementedException();
            return;
        }

        var domainEvent = domainEventResult.ResultValue;

        switch (domainEvent)
        {
            case EdgeTypes.DomainEvent.AccountEvent accountEvent:
                HanldeAccountEvent(accountEvent);
                break;
            default:
                throw new NotImplementedException();
        }
    }

    private void HanldeAccountEvent(EdgeTypes.DomainEvent.AccountEvent accountEventInfo)
    {
        var accountId = accountEventInfo.Item1;
        var accountEvent = accountEventInfo.Item2;
        switch (accountEvent)
        {
            case Account.Event.OrderCreated orderCreatedEvent:
                //exchange.PlaceOrder(orderCreatedEvent.Item, accountId);
                claims.Claim<TBDAsset>(accountId, [Utils.toTBDAsset(orderCreatedEvent.Item)]);
                break;
            default:
                return;
        }
    }
}
