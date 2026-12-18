namespace Application;

public enum ProcessAnticipationOutcome
{
    Approved,
    Rejected,
    AlreadyProcessed
}

public sealed record ProcessAnticipationRequestResult
{
    public ProcessAnticipationOutcome Outcome { get; }

    // Private constructor + static factories keep outcome construction explicit and consistent (ADR-0024, ADR-0028).
    private ProcessAnticipationRequestResult(ProcessAnticipationOutcome outcome)
    {
        Outcome = outcome;
    }

    public static ProcessAnticipationRequestResult Approved() =>
        new(ProcessAnticipationOutcome.Approved);

    public static ProcessAnticipationRequestResult Rejected() =>
        new(ProcessAnticipationOutcome.Rejected);

    public static ProcessAnticipationRequestResult AlreadyProcessed() =>
        new(ProcessAnticipationOutcome.AlreadyProcessed);
}
