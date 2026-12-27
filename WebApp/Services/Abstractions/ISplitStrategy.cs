using WebApp.Database.Entities;
using WebApp.Models;

namespace WebApp.Services.Abstractions;

/// <summary>One way of splitting an expense between its participants.</summary>
public interface ISplitStrategy
{
    SplitType Type { get; }

    /// <summary>
    /// Every implementation honours the same contract: invalid input gives a failed result, never an exception;
    /// a successful result has one share per participant, in the order received, adding up to the total.
    /// A share may be 0 when the total is too small to reach everyone.
    /// </summary>
    OperationResult<IReadOnlyList<ShareAllocation>> Split(
        decimal total, IReadOnlyList<SplitParticipant> participants);

    /// <summary>
    /// The value the participant typed to get this share, shown again when the expense is edited.
    /// <c>null</c> if this way of splitting has no value per participant.
    /// </summary>
    decimal? GetEnteredValue(ShareAllocation share);
}
