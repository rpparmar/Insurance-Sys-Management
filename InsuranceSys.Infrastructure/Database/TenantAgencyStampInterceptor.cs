using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace InsuranceSys.Infrastructure.Database
{
    /// <summary>
    /// Writes the signed-in agency onto any tenant row whose AgencyID is still empty.
    /// A value already stored on the row is left unchanged.
    /// </summary>
    public sealed class TenantAgencyStampInterceptor : SaveChangesInterceptor
    {
        private readonly int? _agencyId;

        /// <summary>Creates the interceptor for one request. A null or non-positive id does not stamp.</summary>
        public TenantAgencyStampInterceptor(int? agencyId)
        {
            _agencyId = agencyId;
        }

        /// <inheritdoc />
        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            StampMissingAgency(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        /// <inheritdoc />
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            StampMissingAgency(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        /// <summary>Sets AgencyID from the signed-in agency when the tracked value is null.</summary>
        private void StampMissingAgency(DbContext? context)
        {
            if (context == null || _agencyId is not int agencyId || agencyId <= 0)
                return;

            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified))
                    continue;

                var property = entry.Metadata.FindProperty(nameof(InsuranceSys.Domain.Entities.CustomerEntity.AgencyID));
                if (property == null || property.ClrType != typeof(int?))
                    continue;

                if (entry.Property(property.Name).CurrentValue == null)
                    entry.Property(property.Name).CurrentValue = agencyId;
            }
        }
    }
}
