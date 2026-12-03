#region Purpose
// Marker interface tagging aggregate roots — the consistency boundary the domain invariants
// guard validates before every persisted change, and that TWA0011 requires to declare a nested
// Invariants validator.
#endregion
#region Design
// IAggregateRoot: Marker interface for an aggregate root: the consistency boundary that
// DomainInvariantsGuard validates before every persisted change. An aggregate root inherits, is
// constructed only through a fail-closed static Create factory, exposes only named mutation methods
// (no public setters), and declares a private nested Invariants validator (enforced at build time
// by rule TWA0011; the validator must be private per rule TWA0012 so it is never picked up by
// request-validator auto-registration).
#endregion

namespace TimeWarp.Foundation.Entities;

public interface IAggregateRoot;
