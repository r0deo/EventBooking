# ADR 003: Seat hold concurrency strategy

## Status
Accepted

## Context
Two customers can try to hold the same seat at the same moment.
A simple read, check, then save lets both succeed, and the last save
silently overwrites the first (lost update).
A group hold must be all-or-nothing: if one seat is taken, none are held.
EventSeat already has a RowVersion concurrency token.

## Options

### 1. Optimistic concurrency (RowVersion)
Load the seats, check them in C#, mark them Held, and save all of them
in one SaveChanges. EF adds "WHERE RowVersion = @old" to each UPDATE.
- Pros: already in place and tested; one SaveChanges is one transaction,
  so all-or-nothing comes for free; no locks, nobody waits.
- Cons: two round trips (read, then save); under heavy contention most
  requests get a conflict.

### 2. Atomic conditional UPDATE (ExecuteUpdateAsync)
One UPDATE with "WHERE Status = 'Available' OR hold expired", then check
that the affected row count equals the number of requested seats.
- Pros: one round trip; the check and the change happen in one statement.
- Cons: a partial result needs a manual transaction and rollback; the
  expired-hold rule is written again as SQL; RowVersion is not checked.

### 3. Pessimistic locking (UPDLOCK)
Lock the rows when reading them so other requests wait.
- Pros: nobody can change a seat while it is being held.
- Cons: requests wait on each other; risk of deadlocks; needs raw SQL.

## Decision
Option 1. Load the requested EventSeats, verify each one is Available
or has an expired hold, set Status, HoldExpiresAt and HeldByUserId,
and save them all in a single SaveChanges.
A DbUpdateConcurrencyException returns 409 Conflict.

## What we give up
- Two round trips per hold.
- Under heavy contention many customers get 409 and must pick again.
  There is no automatic retry.
- All seats must be saved in one SaveChanges, or all-or-nothing breaks.
- If holds become a bottleneck, we move to option 2.
