using WebApp.Database.Entities;
using WebApp.Models;

namespace WebApp.Services.Splitting;

/// <summary>Each participant's value is their percentage of the total.</summary>
public class PercentageSplitStrategy : SplitStrategyBase
{
    private const string WrongSumError = "Procentele introduse trebuie să dea exact 100.";

    public override SplitType Type => SplitType.Percentage;

    public override decimal? GetEnteredValue(ShareAllocation share) => share.Percentage;

    protected override OperationResult<IReadOnlyList<ShareAllocation>> Allocate(
        decimal total, IReadOnlyList<SplitParticipant> participants)
    {
        var error = ValidateValues(participants);
        if (error != null)
        {
            return Fail(error);
        }

        // A percentage above 100 is rejected first, so that huge values cannot overflow the sum.
        if (participants.Any(participant => participant.Value > 100m)
            || participants.Sum(participant => participant.Value!.Value) != 100m)
        {
            return Fail(WrongSumError);
        }

        var amounts = RoundToTotal(total, participants.Select(participant => total * (participant.Value!.Value / 100m)));

        return Success(participants.Select((participant, i) =>
            new ShareAllocation(participant.UserId, amounts[i], participant.Value)));
    }
}
