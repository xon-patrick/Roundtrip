using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Splitting;

/// <summary>The checks and the rounding shared by the strategies.</summary>
public abstract class SplitStrategyBase : ISplitStrategy
{
    // The largest amount a decimal(12,2) column holds; it also keeps the arithmetic far from overflowing.
    private const decimal MaxTotal = 9999999999.99m;

    private const string NoParticipantsError = "Alegeți cel puțin un participant.";
    private const string DuplicateParticipantError = "Un participant apare de mai multe ori.";
    private const string InvalidTotalError = "Suma totală trebuie să fie mai mare decât 0 și să aibă cel mult 2 zecimale.";
    private const string TotalTooLargeError = "Suma totală nu poate depăși 9999999999.99.";
    private const string InvalidValueError =
        "Fiecare participant trebuie să aibă o valoare mai mare decât 0, cu cel mult 2 zecimale.";

    public abstract SplitType Type { get; }

    public abstract decimal? GetEnteredValue(ShareAllocation share);

    public OperationResult<IReadOnlyList<ShareAllocation>> Split(
        decimal total, IReadOnlyList<SplitParticipant> participants)
    {
        if (participants.Count == 0)
        {
            return Fail(NoParticipantsError);
        }

        if (participants.DistinctBy(participant => participant.UserId).Count() != participants.Count)
        {
            return Fail(DuplicateParticipantError);
        }

        if (!IsPositiveWithTwoDecimals(total))
        {
            return Fail(InvalidTotalError);
        }

        if (total > MaxTotal)
        {
            return Fail(TotalTooLargeError);
        }

        return Allocate(total, participants);
    }

    /// <summary>Called only with a valid total and a non-empty list without duplicates.</summary>
    protected abstract OperationResult<IReadOnlyList<ShareAllocation>> Allocate(
        decimal total, IReadOnlyList<SplitParticipant> participants);

    protected static OperationResult<IReadOnlyList<ShareAllocation>> Fail(string error) =>
        OperationResult<IReadOnlyList<ShareAllocation>>.Fail(error);

    protected static OperationResult<IReadOnlyList<ShareAllocation>> Success(IEnumerable<ShareAllocation> shares) =>
        OperationResult<IReadOnlyList<ShareAllocation>>.Success(shares.ToList());

    /// <summary>The message if a participant's value is missing or invalid, otherwise <c>null</c>.</summary>
    protected static string? ValidateValues(IReadOnlyList<SplitParticipant> participants) =>
        participants.All(participant => participant.Value is { } value && IsPositiveWithTwoDecimals(value))
            ? null
            : InvalidValueError;

    /// <summary>
    /// Rounds each share down to 0.01, then gives 0.01 each, in the order received, until they add up to the total.
    /// </summary>
    protected static decimal[] RoundToTotal(decimal total, IEnumerable<decimal> exactShares)
    {
        var shares = exactShares.Select(share => Math.Round(share, 2, MidpointRounding.ToZero)).ToArray();
        var leftover = total - shares.Sum();
        for (var i = 0; leftover > 0; i++, leftover -= 0.01m)
        {
            shares[i] += 0.01m;
        }

        return shares;
    }

    private static bool IsPositiveWithTwoDecimals(decimal amount) => amount > 0 && decimal.Round(amount, 2) == amount;
}
