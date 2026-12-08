using EduGate.Domain.Applications;

namespace EduGate.Domain.Tests.Applications;

public class ApplicationStateMachineTests
{
    // Deliberately written out again, independent of the production code.
    private static readonly HashSet<(ApplicationStatus, ApplicationStatus)> Allowed =
    [
        (ApplicationStatus.Draft, ApplicationStatus.Submitted),
        (ApplicationStatus.Draft, ApplicationStatus.Withdrawn),
        (ApplicationStatus.Submitted, ApplicationStatus.UnderReview),
        (ApplicationStatus.Submitted, ApplicationStatus.Withdrawn),
        (ApplicationStatus.UnderReview, ApplicationStatus.Accepted),
        (ApplicationStatus.UnderReview, ApplicationStatus.Waitlisted),
        (ApplicationStatus.UnderReview, ApplicationStatus.Rejected),
        (ApplicationStatus.Waitlisted, ApplicationStatus.Accepted),
        (ApplicationStatus.Waitlisted, ApplicationStatus.Rejected),
        (ApplicationStatus.Waitlisted, ApplicationStatus.Withdrawn),
        (ApplicationStatus.Accepted, ApplicationStatus.Withdrawn),
    ];

    public static TheoryData<ApplicationStatus, ApplicationStatus, bool> AllPairs()
    {
        var data = new TheoryData<ApplicationStatus, ApplicationStatus, bool>();
        var all = Enum.GetValues<ApplicationStatus>();
        foreach (var from in all)
            foreach (var to in all)
                data.Add(from, to, Allowed.Contains((from, to)));
        return data;
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void CanTransition_matches_the_documented_table(
        ApplicationStatus from, ApplicationStatus to, bool expected)
    {
        Assert.Equal(expected, ApplicationStateMachine.CanTransition(from, to));
    }

    [Theory]
    [InlineData(ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Withdrawn)]
    public void Terminal_states_allow_no_transitions(ApplicationStatus terminal)
    {
        foreach (var to in Enum.GetValues<ApplicationStatus>())
            Assert.False(ApplicationStateMachine.CanTransition(terminal, to));
    }

    [Fact]
    public void EnsureCanTransition_throws_for_an_invalid_move()
    {
        Assert.Throws<DomainException>(() =>
            ApplicationStateMachine.EnsureCanTransition(ApplicationStatus.Draft, ApplicationStatus.Accepted));
    }
}
