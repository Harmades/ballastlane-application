namespace Tasked.Domain.Common;

/// <summary>
/// A value that may be absent. Distinguishes "not sent" from "sent as null" for JSON Merge Patch (RFC 7396, TR-56).
/// </summary>
public readonly record struct Optional<T>
{
    private readonly T _value;

    internal Optional(T value)
    {
        _value = value;
        HasValue = true;
    }

    public bool HasValue { get; }

    public T Value => HasValue ? _value : throw new InvalidOperationException("Optional has no value.");
}

/// <summary>Factory for <see cref="Optional{T}"/>.</summary>
public static class Optional
{
    public static Optional<T> Of<T>(T value) => new(value);
}
