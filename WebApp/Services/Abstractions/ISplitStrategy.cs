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
}
