using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Implementations;

public class TripEventService(WebAppDatabaseContext context) : ITripEventService
{
    private const int MaxTextLength = 255;
    private const decimal MaxCost = 9999999999.99m;

    private const string MissingTitleError = "Titlul este obligatoriu.";
    private const string TitleTooLongError = "Titlul poate avea cel mult 255 de caractere.";
    private const string MissingLocationError = "Locul este obligatoriu.";
    private const string LocationTooLongError = "Locul poate avea cel mult 255 de caractere.";
    private const string MissingStartError = "Data și ora sunt obligatorii.";
    private const string CostOutOfRangeError = "Costul estimat trebuie să fie între 0 și 9999999999.99.";
    private const string CostTooPreciseError = "Costul estimat poate avea cel mult 2 zecimale.";

    /// <summary>Whether the event is on a day of the trip, at any hour; the first and the last day count.</summary>
    public static bool IsWithinTrip(DateTime startsAt, DateOnly startDate, DateOnly endDate)
    {
        var date = DateOnly.FromDateTime(startsAt);
        return date >= startDate && date <= endDate;
    }

    public async Task<TripEvents?> GetEvents(Guid tripId)
    {
        var trip = await FindTrip(tripId);
        if (trip == null)
        {
            return null;
        }

        var events = await context.Set<TripEvent>()
            .Where(e => e.TripId == tripId)
            .OrderBy(e => e.StartsAt)
            .ThenBy(e => e.Title)
            .ThenBy(e => e.Id)
            .Select(e => new TripEventRecord
            {
                Id = e.Id,
                Title = e.Title,
                Location = e.Location,
                StartsAt = e.StartsAt,
                EstimatedCost = e.EstimatedCost
            })
            .ToListAsync();

        return new TripEvents
        {
            TripId = trip.Id,
            TripName = trip.Name,
            Currency = trip.Currency,
            Events = events,
            TotalEstimatedCost = events.Sum(e => e.EstimatedCost ?? 0)
        };
    }

    public async Task<TripEventFormModel?> GetCreateForm(Guid tripId)
    {
        var trip = await FindTrip(tripId);
        return trip == null
            ? null
            : new TripEventFormModel { TripId = tripId, StartsAt = trip.StartDate.ToDateTime(new TimeOnly(12, 0)) };
    }

    public async Task<TripEventFormModel?> GetEditForm(Guid id)
    {
        return await context.Set<TripEvent>()
            .Where(e => e.Id == id)
            .Select(e => new TripEventFormModel
            {
                Id = e.Id,
                TripId = e.TripId,
                Title = e.Title,
                Location = e.Location,
                StartsAt = e.StartsAt,
                EstimatedCost = e.EstimatedCost
            })
            .FirstOrDefaultAsync();
    }

    public async Task<OperationResult> AddEvent(TripEventFormModel tripEvent)
    {
        var trip = await FindTrip(tripEvent.TripId);
        if (trip == null)
        {
            return OperationResult.NotFound();
        }

        var error = Validate(tripEvent, trip);
        if (error != null)
        {
            return OperationResult.Fail(error);
        }

        var entry = new TripEvent { TripId = trip.Id };
        Apply(tripEvent, entry);
        context.Add(entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> UpdateEvent(TripEventFormModel tripEvent)
    {
        var entry = await context.Set<TripEvent>()
            .Include(e => e.Trip)
            .FirstOrDefaultAsync(e => e.Id == tripEvent.Id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        tripEvent.TripId = entry.TripId;
        var error = Validate(tripEvent, entry.Trip);
        if (error != null)
        {
            return OperationResult.Fail(error);
        }

        Apply(tripEvent, entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteEvent(Guid id)
    {
        var entry = await context.Set<TripEvent>().FirstOrDefaultAsync(e => e.Id == id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        context.Remove(entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    private Task<Trip?> FindTrip(Guid id) => context.Set<Trip>().FirstOrDefaultAsync(trip => trip.Id == id);

    /// <summary>The first rule the event breaks, or null.</summary>
    private static string? Validate(TripEventFormModel form, Trip trip)
    {
        if (string.IsNullOrWhiteSpace(form.Title))
        {
            return MissingTitleError;
        }

        if (form.Title.Trim().Length > MaxTextLength)
        {
            return TitleTooLongError;
        }

        if (string.IsNullOrWhiteSpace(form.Location))
        {
            return MissingLocationError;
        }

        if (form.Location.Trim().Length > MaxTextLength)
        {
            return LocationTooLongError;
        }

        if (form.StartsAt == null)
        {
            return MissingStartError;
        }

        if (!IsWithinTrip(form.StartsAt.Value, trip.StartDate, trip.EndDate))
        {
            return "Data evenimentului trebuie să fie în intervalul excursiei " +
                   $"({trip.StartDate:dd.MM.yyyy} - {trip.EndDate:dd.MM.yyyy}).";
        }

        if (form.EstimatedCost is < 0 or > MaxCost)
        {
            return CostOutOfRangeError;
        }

        // The column keeps 2 decimals, so more would be rounded silently.
        return form.EstimatedCost is { } cost && decimal.Round(cost, 2) != cost ? CostTooPreciseError : null;
    }

    private static void Apply(TripEventFormModel form, TripEvent entry)
    {
        entry.Title = form.Title.Trim();
        entry.Location = form.Location.Trim();
        // A wall-clock time: Npgsql refuses a UTC value in a column without time zone.
        entry.StartsAt = DateTime.SpecifyKind(form.StartsAt!.Value, DateTimeKind.Unspecified);
        entry.EstimatedCost = form.EstimatedCost;
    }
}
