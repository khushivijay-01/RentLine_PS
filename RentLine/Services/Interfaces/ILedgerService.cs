using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface ILedgerService
{
    LedgerResult Get();
    StatementResult GetStatement(int? stayId, int? flatId, string? flatNumber);
    ReceiptQueryResult GetReceipts();
    CommandResult RecordDeposit(DepositRequest request);
    CommandResult RunRent(RentRunRequest request);
    PaymentReceiptView RecordPayment(PaymentRequest request);
    CommandResult RecordAdjustment(AdjustmentRequest request);
    CommandResult RunFees(FeeRunRequest request);
    CommandResult ApplyDeposit(int stayId);
}
