namespace WebApp.Models;

public record DebtTransfer(Guid FromUserId, Guid ToUserId, decimal Amount);
