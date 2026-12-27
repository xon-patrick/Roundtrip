using WebApp.Models;

namespace WebApp.Services.Abstractions;

public interface ITripService
{
    /// <summary>All trips, the latest start date first.</summary>
    Task<List<TripRecord>> GetTrips();

    Task<TripDetails?> GetTrip(Guid id);

    Task<TripFormModel?> GetTripForm(Guid id);

    /// <summary>Returns the id of the new trip.</summary>
    Task<OperationResult<Guid>> AddTrip(TripFormModel trip);

    Task<OperationResult> UpdateTrip(TripFormModel trip);

    /// <summary>Deletes the trip together with its data.</summary>
    Task<OperationResult> DeleteTrip(Guid id);
}
