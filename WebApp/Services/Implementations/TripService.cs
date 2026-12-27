using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Implementations;

public class TripService(WebAppDatabaseContext context, ITripMemberService memberService) : ITripService
{
    private const string EndBeforeStartError = "Data de sfârșit nu poate fi înaintea datei de început.";
    private const string UnknownCurrencyError = "Moneda aleasă nu este acceptată.";
    private const string CurrencyInUseError =
        "Moneda nu mai poate fi schimbată, deoarece excursia are deja cheltuieli sau plăți.";
    private const string EventOutsideTripError =
        "Perioada nu poate fi schimbată astfel, deoarece cel puțin un eveniment ar rămâne în afara ei. " +
        "Mutați sau ștergeți mai întâi evenimentul.";

    public async Task<List<TripRecord>> GetTrips()
    {
        return await Project(context.Set<Trip>()
                .OrderByDescending(trip => trip.StartDate)
                .ThenBy(trip => trip.Name)
                .ThenBy(trip => trip.Id))
            .ToListAsync();
    }

    public async Task<TripDetails?> GetTrip(Guid id)
    {
        var trip = await Project(context.Set<Trip>().Where(trip => trip.Id == id)).FirstOrDefaultAsync();
        if (trip == null)
        {
            return null;
        }

        return new TripDetails
        {
            Trip = trip,
            Members = await memberService.GetMembers(id),
            AvailableUsers = await memberService.GetAvailableUsers(id)
        };
    }

    public async Task<TripFormModel?> GetTripForm(Guid id)
    {
        return await context.Set<Trip>()
            .Where(trip => trip.Id == id)
            .Select(trip => new TripFormModel
            {
                Id = trip.Id,
                Name = trip.Name,
                Destination = trip.Destination,
                StartDate = trip.StartDate,
                EndDate = trip.EndDate,
                Currency = trip.Currency
            })
            .FirstOrDefaultAsync();
    }

    public async Task<OperationResult<Guid>> AddTrip(TripFormModel trip)
    {
        var error = Validate(trip);
        if (error != null)
        {
            return OperationResult<Guid>.Fail(error);
        }

        var entry = new Trip();
        Apply(trip, entry);
        context.Add(entry);
        await context.SaveChangesAsync();
        return OperationResult<Guid>.Success(entry.Id);
    }

    public async Task<OperationResult> UpdateTrip(TripFormModel trip)
    {
        var entry = await context.Set<Trip>().FirstOrDefaultAsync(e => e.Id == trip.Id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        var error = Validate(trip);
        if (error != null)
        {
            return OperationResult.Fail(error);
        }

        // Amounts are stored without a currency, so changing it would silently change their value.
        if (trip.Currency != entry.Currency && await HasMoney(entry.Id))
        {
            return OperationResult.Fail(CurrencyInUseError);
        }

        if (await HasEventOutside(entry.Id, trip.StartDate!.Value, trip.EndDate!.Value))
        {
            return OperationResult.Fail(EventOutsideTripError);
        }

        Apply(trip, entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteTrip(Guid id)
    {
        var entry = await context.Set<Trip>().FirstOrDefaultAsync(trip => trip.Id == id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        // The database cascades the deletion to the members, expenses, events and settlements.
        context.Remove(entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    private static IQueryable<TripRecord> Project(IQueryable<Trip> trips) =>
        trips.Select(trip => new TripRecord
        {
            Id = trip.Id,
            Name = trip.Name,
            Destination = trip.Destination,
            StartDate = trip.StartDate,
            EndDate = trip.EndDate,
            Currency = trip.Currency,
            MemberCount = trip.Members.Count
        });

    private static string? Validate(TripFormModel trip)
    {
        if (trip.EndDate < trip.StartDate)
        {
            return EndBeforeStartError;
        }

        return Currencies.All.Contains(trip.Currency) ? null : UnknownCurrencyError;
    }

    private static void Apply(TripFormModel form, Trip entry)
    {
        entry.Name = form.Name.Trim();
        entry.Destination = form.Destination.Trim();
        entry.StartDate = form.StartDate!.Value;
        entry.EndDate = form.EndDate!.Value;
        entry.Currency = form.Currency;
    }

    private async Task<bool> HasEventOutside(Guid tripId, DateOnly startDate, DateOnly endDate)
    {
        var times = await context.Set<TripEvent>()
            .Where(e => e.TripId == tripId)
            .Select(e => e.StartsAt)
            .ToListAsync();
        return times.Any(time => !TripEventService.IsWithinTrip(time, startDate, endDate));
    }

    private async Task<bool> HasMoney(Guid tripId) =>
        await context.Set<Expense>().AnyAsync(expense => expense.TripId == tripId)
        || await context.Set<Settlement>().AnyAsync(settlement => settlement.TripId == tripId);
}
