#region Purpose
// Identity of one EfPaymentReferenceStore.TryConsumeAsync call, written on the spent-reference row it inserts.
#endregion

#region Design
// Task 611. [TypedId] so a consume call id cannot be mixed with another Guid id. Minted once per
// call before the SQL runs, outside PostgresRetryPolicy's retry, so a replayed insert carries the
// same id and can recognize the row its own first attempt committed. It lives under
// platform/postgres (compiled into web-ids by the -ids.cs grammar) because only the EF store mints
// or reads it; a generated app with the postgres flag off does not compile it.
#endregion

namespace TimeWarp.Architecture.Payment;

[TypedId]
public readonly partial record struct ConsumeId;
