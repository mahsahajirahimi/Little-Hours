using System;
using LittleHours.Domain.ValueObjects.Companion;

namespace LittleHours.Domain.Aggregates.Companion;

public sealed class CompanionProfile
{
    public Guid Id { get; }

    public CompanionName Name { get; private set; }

    private CompanionProfile(
        Guid id,
        CompanionName name)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Companion ID cannot be empty.",
                nameof(id));
        }

        Id = id;
        Name = name;
    }

    public static CompanionProfile Create(string name)
    {
        return new CompanionProfile(
            Guid.NewGuid(),
            CompanionName.Create(name));
    }

    public static CompanionProfile Rehydrate(
        Guid id,
        string name)
    {
        return new CompanionProfile(
            id,
            CompanionName.Create(name));
    }

    public void Rename(string name)
    {
        Name = CompanionName.Create(name);
    }
}
