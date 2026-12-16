namespace EventBooking.Api.Tests.Infrastructure;

// One ApiFactory (one SQL Server container) shared by every test class in this collection.
// Classes in the same collection run one after another, not in parallel.
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
