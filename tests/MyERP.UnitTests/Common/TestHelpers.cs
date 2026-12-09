using System.Reflection;

namespace MyERP.UnitTests.Common;

internal static class TestHelpers
{
    /// <summary>
    /// Sets a property whose setter is private (e.g. database ids), so tests can
    /// build entities that would normally only get their key from the database.
    /// </summary>
    public static T With<T>(this T entity, string propertyName, object? value)
    {
        var property = typeof(T).GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException(
                $"Property '{propertyName}' was not found on {typeof(T).Name}.");

        var setter = property.GetSetMethod(nonPublic: true)
            ?? throw new InvalidOperationException(
                $"Property '{propertyName}' on {typeof(T).Name} has no setter.");

        setter.Invoke(entity, [value]);
        return entity;
    }
}
