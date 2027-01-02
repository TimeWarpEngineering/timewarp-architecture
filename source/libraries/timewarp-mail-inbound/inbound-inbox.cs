#region Purpose
// Commit authenticated retrieval jobs, reconcile independent copies and replay unfinished work.
#endregion

#region Design
// A webhook can acknowledge as soon as Accept returns true. A runner calls Replay on startup
// and subsequent passes. Retrieval can be repeated, so the write checks the snapshot again.
// Consumers use InboxWork.IdempotencyKey across a crash after an external write. Named actions
// share a key per token. Other work uses the effect and disposition. Consumers must not reenter
// the inbox. Only the winning delivery supplies
// proposal text. A named action receives no body. Queue mailbox UIDs in ascending scan order.
#endregion

namespace TimeWarp.Mail.Inbound;

public sealed partial class InboundInbox
{
  private readonly InboxStore InboxStore;
  private readonly TimeProvider TimeProvider;
  private const int RetryLimit = 3;

  public InboundInbox() : this(new MemoryInboxStore()) { }

  internal InboundInbox(InboxStore inboxStore, TimeProvider? timeProvider = null)
  {
    InboxStore = inboxStore;
    TimeProvider = timeProvider ?? TimeProvider.System;
  }

  public bool Accept(InboundDelivery inboundDelivery, bool transportAuthenticated)
  {
    ArgumentNullException.ThrowIfNull(inboundDelivery);
    if (!transportAuthenticated)
    {
      return false;
    }

    return InboxStore.Commit(inboxRows =>
    {
      if (inboxRows.Read<Evidence>(inboundDelivery.Key) is null)
      {
        Save(inboxRows, new Evidence(inboundDelivery));
      }

      return true;
    });
  }

  public InboxEffect? Effect(InboundDelivery inboundDelivery) => InboxStore.Commit(inboxRows =>
    inboxRows.Read<Evidence>(inboundDelivery.Key)?.EffectKey is string key ? inboxRows.Read<InboxEffect>(key) : null);

  public InboxState? State(InboundDelivery inboundDelivery) => InboxStore.Commit<InboxState?>(inboxRows =>
    inboxRows.Read<Evidence>(inboundDelivery.Key) switch
    {
      null => null,
      { EffectKey: null } => InboxState.RetrievePending,
      { EffectKey: string key } => inboxRows.Read<InboxEffect>(key)!.InboxState,
    });

  public bool IsDurable => InboxStore is not MemoryInboxStore;

  public Task Replay(Func<InboundDelivery, Task<InboundMessage>> retrieve, Action<InboxWork> consume,
    Func<PrincipalId, ReplyBinding, bool> authorize) =>
    Replay(null, retrieve, consume, authorize);

  public Task ReplayWebhook(string providerId, Func<InboundDelivery, Task<InboundMessage>> retrieve, Action<InboxWork> consume,
    Func<PrincipalId, ReplyBinding, bool> authorize)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
    return Replay(providerId, retrieve, consume, authorize);
  }

  private async Task Replay(string? providerId, Func<InboundDelivery, Task<InboundMessage>> retrieve, Action<InboxWork> consume,
    Func<PrincipalId, ReplyBinding, bool> authorize)
  {
    ArgumentNullException.ThrowIfNull(retrieve);
    ArgumentNullException.ThrowIfNull(consume);
    ArgumentNullException.ThrowIfNull(authorize);
    List<Exception> failures = [];
    Evidence[] pending = InboxStore.Commit(inboxRows => inboxRows.Find()
      .Where(itemEvidence => providerId is null ||
        (itemEvidence.InboundDelivery.EventId is not null && itemEvidence.InboundDelivery.Source == providerId)).ToArray());
    foreach (Evidence evidence in pending)
    {
      try
      {
        if (evidence.EffectKey is null || (evidence.Disposition == Disposition.VerdictPending &&
            State(evidence.InboundDelivery) != InboxState.Stored))
        {
          InboundMessage inboundMessage = await retrieve(evidence.InboundDelivery).ConfigureAwait(false);
          Record(evidence.InboundDelivery, inboundMessage, evidence.Retries);
        }
      }
      catch (Exception exception) when (exception is not (OutOfMemoryException or AccessViolationException or StackOverflowException))
      {
        failures.Add(exception);
      }
    }

    foreach (InboundDelivery inboundDelivery in pending.Select(itemEvidence => itemEvidence.InboundDelivery))
    {
      try
      {
        DecideStored(inboundDelivery);
        Consume(inboundDelivery, consume, authorize);
      }
      catch (Exception exception) when (exception is not (OutOfMemoryException or AccessViolationException or StackOverflowException))
      {
        failures.Add(exception);
      }
    }

    foreach (string mailboxId in pending.Where(itemEvidence => itemEvidence.InboundDelivery.EventId is null)
      .Select(itemEvidence => itemEvidence.InboundDelivery.Source).Distinct(StringComparer.Ordinal))
    {
      try
      {
        Advance(mailboxId);
      }
      catch (Exception exception) when (exception is not (OutOfMemoryException or AccessViolationException or StackOverflowException))
      {
        failures.Add(exception);
      }
    }

    if (failures.Count > 0)
    {
      throw new AggregateException(failures);
    }
  }

  internal void Record(InboundDelivery inboundDelivery, InboundMessage inboundMessage, int retries = 0)
  {
    if (!inboundMessage.Decision.TransportAuthenticated)
    {
      return;
    }

    InboxStore.Commit(inboxRows =>
    {
      Evidence? evidence = inboxRows.Read<Evidence>(inboundDelivery.Key);
      if (inboundDelivery.EventId is null &&
          inboxRows.Read<MailboxCursor>("mailboxCursor:" + inboundDelivery.Source) is MailboxCursor mailboxCursor &&
          mailboxCursor.UidValidity != inboundDelivery.UidValidity)
      {
        return false;
      }

      if (evidence is null || evidence.Retries != retries ||
          (evidence.EffectKey is not null && evidence.Disposition != Disposition.VerdictPending))
      {
        return false;
      }

      string key = evidence.EffectKey ?? EffectKey(inboundDelivery, inboundMessage.MessageId);
      (Decision decision, string? tokenKey) = Correlate(inboxRows, inboundMessage);
      decision = decision with
      {
        Provenance = inboundDelivery.EventId is null ? Provenance.MailboxScan : Provenance.Webhook,
      };
      Disposition disposition = Decide(decision);
      int attempts = evidence.EffectKey is null ? 0 : retries + 1;
      if (disposition == Disposition.VerdictPending && attempts >= RetryLimit)
      {
        disposition = Disposition.Rejected;
      }

      InboxEffect? inboxEffect = inboxRows.Read<InboxEffect>(key);
      Dictionary<string, AttachmentOutcome?> attachments = new(evidence.Attachments ?? []);
      foreach (string id in inboundMessage.KeptAttachments)
      {
        attachments.TryAdd(id, null);
      }

      Save(inboxRows, evidence with
      {
        EffectKey = key,
        TokenKey = tokenKey,
        Disposition = disposition,
        Retries = attempts,
        Text = inboundMessage.PlainText ?? "",
        Attachments = attachments,
      });
      inboxRows.Write(key, new InboxEffect(key, InboxState.Stored, null, inboxEffect?.ExecutedDisposition));
      return true;
    });
  }

  internal void DecideStored(InboundDelivery inboundDelivery) => InboxStore.Commit(inboxRows =>
  {
    if (inboxRows.Read<Evidence>(inboundDelivery.Key)?.EffectKey is not string key ||
        inboxRows.Read<InboxEffect>(key) is not { InboxState: InboxState.Stored } inboxEffect)
    {
      return false;
    }

    Disposition disposition = ReconcileVerdicts(inboxRows.Find(effect: key).Select(itemEvidence => itemEvidence.Disposition!.Value));
    bool run = inboxEffect.ExecutedDisposition is not Disposition executedDisposition || Reconcile(executedDisposition, disposition).Run;
    inboxRows.Write(key, inboxEffect with { InboxState = run ? InboxState.Decided : InboxState.Consumed, Disposition = disposition });
    return true;
  });

  internal void Consume(InboundDelivery inboundDelivery, Action<InboxWork> consume,
    Func<PrincipalId, ReplyBinding, bool> authorize) => InboxStore.Commit(inboxRows =>
  {
    ArgumentNullException.ThrowIfNull(authorize);
    if (inboxRows.Read<Evidence>(inboundDelivery.Key)?.EffectKey is not string key ||
        inboxRows.Read<InboxEffect>(key) is not { Disposition: Disposition disposition } inboxEffect ||
        disposition == Disposition.VerdictPending)
    {
      return false;
    }

    Evidence[] copies = inboxRows.Find(effect: key).ToArray();
    if (inboxEffect.InboxState == InboxState.Decided)
    {
      Evidence winnerEvidence;
      ReplyToken? replyToken;
      while (true)
      {
        winnerEvidence = copies.Where(itemEvidence => itemEvidence.Disposition == disposition)
          .MinBy(itemEvidence => itemEvidence.InboundDelivery.Key, StringComparer.Ordinal)!;
        replyToken = winnerEvidence.TokenKey is string tokenKey ? inboxRows.Read<ReplyToken>(tokenKey) : null;
        bool valid = winnerEvidence.TokenKey is null ||
          (replyToken is { ConsumedBy: null } && replyToken.ExpiresAt > TimeProvider.GetUtcNow());
        if (valid && (disposition != Disposition.NamedAction ||
            (replyToken?.ReplyBinding is { Purpose: Purpose.NamedAction } replyBinding &&
            authorize(replyBinding.PrincipalId, replyBinding))))
        {
          break;
        }

        int index = Array.IndexOf(copies, winnerEvidence);
        copies[index] = winnerEvidence with { Disposition = Disposition.Rejected, TokenKey = null };
        disposition = ReconcileVerdicts(copies.Select(itemEvidence => itemEvidence.Disposition!.Value));
        if (disposition == Disposition.VerdictPending)
        {
          inboxRows.Write(key, inboxEffect with { Disposition = disposition });
          return false;
        }
      }

      if (inboxEffect.ExecutedDisposition is not Disposition previousDisposition || Reconcile(previousDisposition, disposition).Run)
      {
        consume(new InboxWork(key, disposition, winnerEvidence.InboundDelivery,
          disposition == Disposition.UntrustedText ? winnerEvidence.Text : "", replyToken?.ReplyBinding));
        if (disposition == Disposition.NamedAction)
        {
          inboxRows.Write(winnerEvidence.TokenKey!, replyToken! with { ConsumedBy = key });
        }
      }
      else
      {
        disposition = previousDisposition;
      }

      inboxRows.Write(key, inboxEffect with { InboxState = InboxState.Consumed, Disposition = disposition, ExecutedDisposition = disposition });
    }

    foreach (Evidence copyEvidence in copies.Where(itemEvidence => itemEvidence.InboundDelivery.EventId is not null && itemEvidence.Disposition != Disposition.VerdictPending))
    {
      Save(inboxRows, copyEvidence, false);
    }

    return true;
  });

  private static void Save(IInboxRows inboxRows, Evidence evidence, bool pending = true) =>
    inboxRows.Write(evidence.InboundDelivery.Key, evidence, evidence.EffectKey,
      pending && evidence.InboundDelivery.EventId is null ? evidence.InboundDelivery.Source : null, pending);

  private static string EffectKey(InboundDelivery inboundDelivery, string? messageId) =>
    CanonicalMessageId(messageId) is string id ? "inboundMessage:" + id : "inboundDelivery:" + inboundDelivery.Key;

  private static string? CanonicalMessageId(string? messageId)
  {
    string id = messageId?.Trim() ?? "";
    if (id.StartsWith('<', StringComparison.Ordinal) && id.EndsWith('>', StringComparison.Ordinal))
    {
      id = id[1..^1];
    }

    int at = id.IndexOf('@', StringComparison.Ordinal);
    if (Encoding.UTF8.GetByteCount(id) > 998 || at <= 0 || at != id.LastIndexOf('@', StringComparison.Ordinal) || at == id.Length - 1 ||
        id.Any(character => char.IsWhiteSpace(character) || char.IsControl(character) || "<>(),;:\\\"".Contains(character, StringComparison.Ordinal)) ||
        id.Split('@', '.').Any(string.IsNullOrEmpty) ||
        !string.Equals(MimeKit.Utils.MimeUtils.ParseMessageId("<" + id + ">"), id, StringComparison.Ordinal))
    {
      return null;
    }

    return id[..at] + "@" + id[(at + 1)..].ToLowerInvariant();
  }

  public MailboxCursor StartScan(string mailboxId, uint uidValidity)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(mailboxId);
    ArgumentOutOfRangeException.ThrowIfZero(uidValidity);
    return InboxStore.Commit(inboxRows =>
    {
      string key = "mailboxCursor:" + mailboxId;
      MailboxCursor? mailboxCursor = inboxRows.Read<MailboxCursor>(key);
      if (mailboxCursor?.UidValidity != uidValidity)
      {
        foreach (Evidence evidence in inboxRows.Find(mailbox: mailboxId).ToArray())
        {
          if (evidence.InboundDelivery.UidValidity == uidValidity)
          {
            continue;
          }

          if (evidence.EffectKey is not string effectKey)
          {
            Save(inboxRows, evidence, false);
            continue;
          }

          InboxEffect inboxEffect = inboxRows.Read<InboxEffect>(effectKey)!;
          if (evidence.Disposition == Disposition.VerdictPending)
          {
            Save(inboxRows, evidence with { Disposition = Disposition.Rejected });
            inboxRows.Write(effectKey, inboxEffect with { InboxState = InboxState.Stored, Disposition = null });
          }
          else if (inboxEffect.InboxState == InboxState.Consumed)
          {
            Save(inboxRows, evidence, false);
          }
        }

        mailboxCursor = new MailboxCursor(uidValidity, 0);
        inboxRows.Write(key, mailboxCursor);
      }

      return mailboxCursor;
    });
  }

  public IReadOnlyList<string> PendingAttachments(InboundDelivery inboundDelivery) =>
    InboxStore.Commit(inboxRows => inboxRows.Read<Evidence>(inboundDelivery.Key)?.Attachments?
      .Where(pair => pair.Value is null).Select(pair => pair.Key).ToArray() ?? []);

  public void ResolveAttachment(InboundDelivery inboundDelivery, string attachmentId, AttachmentOutcome attachmentOutcome)
  {
    if (attachmentOutcome is not (AttachmentOutcome.Durable or AttachmentOutcome.Dropped))
    {
      throw new ArgumentOutOfRangeException(nameof(attachmentOutcome));
    }

    InboxStore.Commit(inboxRows =>
    {
      Evidence evidence = inboxRows.Read<Evidence>(inboundDelivery.Key) ?? throw new InvalidOperationException();
      if (evidence.Attachments?.TryGetValue(attachmentId, out AttachmentOutcome? existingAttachmentOutcome) != true)
      {
        throw new ArgumentException("Unknown attachment.", nameof(attachmentId));
      }

      if (existingAttachmentOutcome is null)
      {
        Dictionary<string, AttachmentOutcome?> attachments = new(evidence.Attachments) { [attachmentId] = attachmentOutcome };
        Save(inboxRows, evidence with { Attachments = attachments });
      }

      return true;
    });
  }

  public MailboxCursor? Advance(string mailboxId) => InboxStore.Commit(inboxRows =>
  {
    string key = "mailboxCursor:" + mailboxId;
    MailboxCursor? mailboxCursor = inboxRows.Read<MailboxCursor>(key);
    if (mailboxCursor is null)
    {
      return null;
    }

    foreach (Evidence evidence in inboxRows.Find(mailbox: mailboxId)
      .OrderBy(itemEvidence => itemEvidence.InboundDelivery.UidValidity == mailboxCursor.UidValidity)
      .ThenBy(itemEvidence => itemEvidence.InboundDelivery.Uid))
    {
      if (evidence.InboundDelivery.UidValidity != mailboxCursor.UidValidity)
      {
        if (evidence.EffectKey is not string oldKey || inboxRows.Read<InboxEffect>(oldKey)?.InboxState == InboxState.Consumed)
        {
          Save(inboxRows, evidence, false);
        }

        continue;
      }

      if (evidence.EffectKey is not string effectKey || evidence.Disposition == Disposition.VerdictPending ||
          inboxRows.Read<InboxEffect>(effectKey) is not { InboxState: InboxState.Decided or InboxState.Consumed } inboxEffect ||
          inboxEffect.Disposition == Disposition.VerdictPending || evidence.Attachments!.Values.Any(attachmentOutcome => attachmentOutcome is null))
      {
        break;
      }

      mailboxCursor = mailboxCursor with { LastSeenUid = Math.Max(mailboxCursor.LastSeenUid, evidence.InboundDelivery.Uid) };
      if (inboxEffect.InboxState == InboxState.Consumed)
      {
        Save(inboxRows, evidence, false);
      }
    }

    inboxRows.Write(key, mailboxCursor);
    return mailboxCursor;
  });
}
