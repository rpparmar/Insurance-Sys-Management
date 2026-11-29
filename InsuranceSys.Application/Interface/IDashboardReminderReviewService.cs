using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Loads the dashboard review list and sends a reminder when a person clicks the row.
/// </summary>
public interface IDashboardReminderReviewService
{
    /// <summary>
    /// Due policies, birthdays, and anniversaries for the signed-in agency.
    /// Returns an empty list for SuperAdmin and does not open a tenant database in that case.
    /// Does not send a message.
    /// </summary>
    Task<IReadOnlyList<DashboardReminderRow>> GetReviewListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends every channel the row allows. A channel that already has a Sent log row is not sent again.
    /// </summary>
    Task<ReminderSendOutcome> SendAsync(ReminderSendCommand command, CancellationToken cancellationToken = default);
}
