using WebApp.Database.Entities;
using WebApp.Models;

namespace WebApp.Services.Splitting;

/// <summary>Each participant's value is the amount they owe.</summary>
public class ExactSplitStrategy : SplitStrategyBase
{
    private const string WrongSumError = "Sumele introduse trebuie să dea exact totalul cheltuielii.";

    public override SplitType Type => SplitType.Exact;

    public override decimal? GetEnteredValue(ShareAllocation share) => share.Amount;

    protected override OperationResult<IReadOnlyList<ShareAllocation>> Allocate(
        decimal total, IReadOnlyList<SplitParticipant> participants)
    {
        var error = ValidateValues(participants);
        if (error != null)
        {
            return Fail(error);
        }

        // An amount above the total is rejected first, so that huge amounts cannot overflow the sum.
        if (participants.Any(participant => participant.Value > total)
            || participants.Sum(participant => participant.Value!.Value) != total)
        {
            return Fail(WrongSumError);
        }

        return Success(participants.Select(participant =>
            new ShareAllocation(participant.UserId, participant.Value!.Value, null)));
    }
}
