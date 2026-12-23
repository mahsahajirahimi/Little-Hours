using System;

namespace LittleHours.Domain.ValueObjects.Companion;

public sealed record CompanionName
{
    public const int MaxLength = 30;

    public string Value { get; }

    private CompanionName(string value)
    {
        Value = value;
    }

    public static CompanionName Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Companion name cannot be empty.",
                nameof(name));
        }

        var normalized = name.Trim();

        if (normalized.Length > MaxLength)
        {
            throw new ArgumentException(
                $"Companion name cannot exceed {MaxLength} characters.",
                nameof(name));
        }

        return new CompanionName(normalized);
    }

    public override string ToString()
    {
        return Value;
    }
}
