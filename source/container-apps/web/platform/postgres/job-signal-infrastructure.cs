#region Purpose
// Wake the local worker only after the transaction that inserted work commits.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed class JobSignal : Microsoft.EntityFrameworkCore.Diagnostics.DbTransactionInterceptor
{
  private readonly System.Threading.Channels.Channel<bool> NotificationChannel = System.Threading.Channels.Channel.CreateBounded<bool>(1);

  internal void Wake() => NotificationChannel.Writer.TryWrite(true);

  public override void TransactionCommitted(System.Data.Common.DbTransaction dbTransaction,
    Microsoft.EntityFrameworkCore.Diagnostics.TransactionEndEventData transactionEndEventData)
  {
    base.TransactionCommitted(dbTransaction, transactionEndEventData);
    (transactionEndEventData.Context as PostgresDbContext)?.ConfirmJobWake(transactionEndEventData.TransactionId);
  }

  public override Task TransactionCommittedAsync(System.Data.Common.DbTransaction dbTransaction,
    Microsoft.EntityFrameworkCore.Diagnostics.TransactionEndEventData transactionEndEventData, CancellationToken cancellationToken = default)
  {
    (transactionEndEventData.Context as PostgresDbContext)?.ConfirmJobWake(transactionEndEventData.TransactionId);
    return base.TransactionCommittedAsync(dbTransaction, transactionEndEventData, cancellationToken);
  }

  public async Task WaitAsync(TimeSpan delay, TimeProvider timeProvider, CancellationToken cancellationToken)
  {
    using var cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    try
    {
      Task<bool> signalTask = NotificationChannel.Reader.WaitToReadAsync(cancellationTokenSource.Token).AsTask();
      var timerTask = Task.Delay(delay, timeProvider, cancellationTokenSource.Token);
      await Task.WhenAny(timerTask, signalTask).ConfigureAwait(false);
      NotificationChannel.Reader.TryRead(out _);
      cancellationToken.ThrowIfCancellationRequested();
    }
    finally
    {
      await cancellationTokenSource.CancelAsync().ConfigureAwait(false);
    }
  }
}
