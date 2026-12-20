namespace LittleHours.Application.DTOs.Rewards;

public sealed record RewardGrantResultDto(
    bool Granted,
    int CoinsGranted,
    int Balance);
