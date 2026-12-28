using RentLine.Entities;

namespace RentLine.Repositories;

public interface ILedgerRepository
{
    int InsertLine(LedgerLine line, string actor);
    IReadOnlyList<LedgerLine> GetLines(int stayId);
    IReadOnlyList<LedgerLine> GetAllLines();
    bool HasCharge(int stayId, string period);
    bool HasLateFee(int chargeLineId);
    bool HasDeposit(int stayId);
    PaymentReceipt? GetReceiptByKey(string key);
    int InsertReceipt(PaymentReceipt receipt, string actor);
    int InsertPayment(PaymentReceipt receipt, LedgerLine line, string actor);
    PaymentReceipt? GetReceipt(int id);
    PaymentReceipt? GetLastReceipt(int stayId);
    IReadOnlyList<PaymentReceipt> GetReceipts();
}
