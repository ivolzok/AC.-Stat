namespace Tests.Application;

internal static class TestEntities
{
    internal static DateTime Start => new(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
    internal static DateTime End => Start.AddHours(2);

    internal static T WithId<T>(T entity, int id) where T : class
    {
        SetProperty(entity, "Id", id);
        return entity;
    }

    // Reproduce values normally materialized by EF Core without accessing a database.
    internal static void SetProperty<T, TValue>(T entity, string propertyName, TValue value) where T : class
    {
        var property = typeof(T).GetProperty(propertyName)
            ?? throw new InvalidOperationException($"Missing fixture property: {typeof(T).Name}.{propertyName}");
        property.SetValue(entity, value);
    }
}
