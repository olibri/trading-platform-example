module Errors


let balanceIsTooLow =  Domain.Errors.RiskBaseBalanceIsToLow
let internalOrderUnavailable orderId =  Domain.Errors.errorInternalOrderUnavailable orderId
let errorExternalOrderUnavailable orderId =  Domain.Errors.errorExternalOrderUnavailable orderId
 