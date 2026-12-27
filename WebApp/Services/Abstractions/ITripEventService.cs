using WebApp.Models;

namespace WebApp.Services.Abstractions;

public interface ITripEventService
{
    /// <summary>The events of the trip in chronological order, with the total of their estimated costs.</summary>
    Task<TripEvents?> GetEvents(Guid tripId);

    /// <summary>A new event of the trip, on its first day at noon.</summary>
    Task<TripEventFormModel?> GetCreateForm(Guid tripId);

    Task<TripEventFormModel?> GetEditForm(Guid id);

    Task<OperationResult> AddEvent(TripEventFormModel tripEvent);

    /// <summary>The event stays in its trip: <c>TripId</c> of the form is overwritten with the stored one.</summary>
    Task<OperationResult> UpdateEvent(TripEventFormModel tripEvent);

    Task<OperationResult> DeleteEvent(Guid id);
}
