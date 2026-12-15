# Decision 002: Repository Pattern vs Direct DbContext

**Status:** Accepted

## Context

We need to decide whether to introduce an `IEventRepository` between our services and EF Core's `DbContext`, or let services communicate directly with `DbContext`.

## Decision

For now, we will use `DbContext` directly without introducing an additional Repository layer.

Our current application does not have complex data access requirements that justify the extra abstraction and code.

## Reasons

- EF Core's `DbContext` already provides Repository and Unit of Work functionality.
- Adding another layer now would introduce additional code without enough practical benefit.
- Our current queries and data operations are relatively straightforward.
- We want to keep the architecture simple and avoid unnecessary abstractions.

## Future Considerations

We may introduce a Repository layer when the application requires stronger isolation between application logic and data persistence, more complex data access operations, or a clear need to centralize data access responsibilities.

Any future introduction should solve an actual problem rather than add abstraction for its own sake.