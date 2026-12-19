#region Purpose
// One applied credit receipt: the receipt id that funded a principal, the amount, and when.
#endregion

#region Design
// LedgerModel generates this row and its mapping.
// The receipt id is the primary key, the same global key InMemoryCreditLedger
// keeps, so a facilitator settle retry with the same id credits once whichever principal it names.
// EfCreditLedger inserts it in the same statement as the balance upsert; EF never saves this type.
// CreditReceipt: A row exists exactly when the receipt has been credited.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed partial class CreditReceipt;
