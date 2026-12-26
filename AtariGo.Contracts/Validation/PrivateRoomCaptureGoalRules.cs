namespace AtariGo.Contracts.Validation;

public static class PrivateRoomCaptureGoalRules
{
    public const int DefaultCaptureGoal = 1;
    private const int IntermediateCaptureGoal = 3;
    private const int ExtendedCaptureGoal = 5;

    public static IReadOnlyList<int> AllowedValues { get; } = Array.AsReadOnly(new[]
    {
        DefaultCaptureGoal,
        IntermediateCaptureGoal,
        ExtendedCaptureGoal
    });

    public static bool IsValid(int captureGoal)
    {
        return AllowedValues.Contains(captureGoal);
    }
}
