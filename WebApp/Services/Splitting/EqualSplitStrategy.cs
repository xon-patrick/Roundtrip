using WebApp.Database.Entities;
using WebApp.Models;

namespace WebApp.Services.Splitting;

/// <summary>Splits the total into equal parts. The participants' values are ignored.</summary>
public class EqualSplitStrategy : SplitStrategyBase
{
    public override SplitType Type => SplitType.Equal;

    public override decimal? GetEnteredValue(ShareAllocation share) => null;

    protected override OperationResult<IReadOnlyList<ShareAllocation>> Allocate(
        decimal total, IReadOnlyList<SplitParticipant> participants)
    {
        var amounts = RoundToTotal(total, Enumerable.Repeat(total / participants.Count, participants.Count));

        return Success(participants.Select((participant, i) =>
            new ShareAllocation(participant.UserId, amounts[i], null)));
    }
}
