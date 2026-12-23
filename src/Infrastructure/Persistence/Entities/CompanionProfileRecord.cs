using System;

namespace LittleHours.Infrastructure.Persistence.Entities;

public sealed class CompanionProfileRecord
{
    public const int SingleProfileSlot = 1;

    public int Slot { get; set; } = SingleProfileSlot;

    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
