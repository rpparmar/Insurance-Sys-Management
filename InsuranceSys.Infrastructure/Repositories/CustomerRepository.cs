using AutoMapper;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceSys.Infrastructure.Repositories
{
    public class CustomerRepository : SharedEFdbContextRepositoryBase, ICustomerService
    {
        private readonly IAdoNetDBContext _dbcontext;
        private readonly IMapper _mapper;
        public CustomerRepository(
            IEFdbContextProvider contextProvider, IAdoNetDBContext dbcontext
            , IMapper mapper) : base(contextProvider)
        {
            _dbcontext = dbcontext;
            _mapper = mapper;
        }

        /// <summary>
        /// Runs one imported row's inserts in a single database transaction.
        /// A failure rolls that row back and leaves the context clear for the next row.
        /// </summary>
        public async Task ExecuteWriteTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(work);
            var context = await GetContextAsync().ConfigureAwait(false);
            var strategy = context.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async ct =>
            {
                context.ChangeTracker.Clear();
                await using var transaction = await context.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
                try
                {
                    await work().ConfigureAwait(false);
                    await transaction.CommitAsync(ct).ConfigureAwait(false);
                }
                finally
                {
                    context.ChangeTracker.Clear();
                }
            }, cancellationToken).ConfigureAwait(false);
        }

        public async Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections)
        {
            try
            {
                return await _dbcontext.GetDataSetAsync(paramCollections, CommandType.StoredProcedure, "Customer_GetAll");
            }
            catch (SqlException ex) when (ex.Number == 8144)
            {
                throw new TenantSchemaMismatchException("Customer_GetAll", ex);
            }
        }

        public async Task<int> CreateCustomerWithEncryptedIdAsync(CustomerEntity customer, Func<int, string> encryptId)
        {
            ArgumentNullException.ThrowIfNull(customer);
            ArgumentNullException.ThrowIfNull(encryptId);

            var context = await GetContextAsync().ConfigureAwait(false);
            var strategy = context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false);
                try
                {
                    var now = DateTime.UtcNow;
                    customer.CreatedOn = now;
                    customer.UpdatedOn = now;
                    await context.EFCustomers.AddAsync(customer).ConfigureAwait(false);
                    await context.SaveChangesAsync().ConfigureAwait(false);

                    customer.EncryptedCustomerId = encryptId(customer.CustomerID);
                    await context.SaveChangesAsync().ConfigureAwait(false);

                    await transaction.CommitAsync().ConfigureAwait(false);
                    var generatedId = customer.CustomerID;
                    context.Entry(customer).State = EntityState.Detached;
                    return generatedId;
                }
                catch
                {
                    context.Entry(customer).State = EntityState.Detached;
                    throw;
                }
            }).ConfigureAwait(false);
        }

        public async Task<int> AddCustomer(CustomerEntity customer)
        {
            return await ExecuteWriteAsync(async context =>
            {
                customer.CreatedOn = DateTime.UtcNow;
                customer.UpdatedOn = DateTime.UtcNow;

                await context.EFCustomers.AddAsync(customer);
                await context.SaveChangesAsync();

                int generatedCustomerId = customer.CustomerID;

                // Detach only this entity — don't affect other tracked entities
                context.Entry(customer).State = EntityState.Detached;

                return generatedCustomerId;
            });
        }

        public async Task<int> AddPolicyDetails(PolicyDetailsEntity policyDetails)
        {
            return await ExecuteWriteAsync(async context =>
            {
                policyDetails.CreatedOn = DateTime.UtcNow;
                policyDetails.UpdatedOn = DateTime.UtcNow;
                await context.EFPolicyDetails.AddAsync(policyDetails);
                await context.SaveChangesAsync();

                int generatedPolicyId = policyDetails.PolicyId;

                // Detach only this entity — don't affect other tracked entities
                context.Entry(policyDetails).State = EntityState.Detached;

                return generatedPolicyId;
            });
        }

        public async Task<int> AddVehicleDetails(PolicyVehicleDetailsEntity vehicleDetails)
        {
            return await ExecuteWriteAsync(async context =>
            {
                vehicleDetails.CreatedOn = DateTime.UtcNow;
                vehicleDetails.UpdatedOn = DateTime.UtcNow;
                await context.EFVehicleDetails.AddAsync(vehicleDetails);
                await context.SaveChangesAsync();

                int generatedVehicleId = vehicleDetails.VehicleId;

                // Detach only this entity — don't affect other tracked entities
                context.Entry(vehicleDetails).State = EntityState.Detached;

                return generatedVehicleId;
            });
        }

        public async Task<int> AddPolicyPaymentDetails(PolicyPaymentDetailsEntity policyPayment)
        {
            return await ExecuteWriteAsync(async context =>
            {
                policyPayment.CreatedOn = DateTime.UtcNow;
                policyPayment.UpdatedOn = DateTime.UtcNow;
                await context.EFPolicyPayment.AddAsync(policyPayment);
                await context.SaveChangesAsync();

                int generatedPolicyId = policyPayment.PolicyId;

                // Detach only this entity — don't affect other tracked entities
                context.Entry(policyPayment).State = EntityState.Detached;

                return generatedPolicyId;
            });
        }

        public async Task<List<PolicyDetailsEntity>> GetPolicyDetailsByCustomerAsync(int customerId)
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFPolicyDetails.AsNoTracking()
                    .Where(p => p.CustomerID == customerId && !p.IsDeleted)
                    .ToListAsync();
            });
        }

        /// <summary>
        /// True when a non-deleted policy in this tenant already uses the policy number.
        /// </summary>
        public async Task<bool> PolicyNumberExistsAsync(string policyNumber, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(policyNumber))
                return false;

            var normalized = policyNumber.Trim().ToLower();
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFPolicyDetails.AsNoTracking()
                    .AnyAsync(p => !p.IsDeleted && p.PolicyNumber.ToLower() == normalized, cancellationToken)
                    .ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        public async Task<PolicyVehicleDetailsEntity?> GetVehicleDetailsByPollicyAsync(int policyId)
        {
            return await ExecuteReadAsync(async context =>
            {                
                return await context.EFVehicleDetails.AsNoTracking()
                    .Where(v => v.PolicyId == policyId)
                    .FirstOrDefaultAsync();
            });
        }

        public async Task<PolicyPaymentDetailsEntity?> GetPolicyPaymentsByPollicyAsync(int policyId)
        {
            return await ExecuteReadAsync(async context =>
            {

                return await context.EFPolicyPayment.AsNoTracking()
                    .Where(pp => pp.PolicyId == policyId)
                    .FirstOrDefaultAsync();
            });
        }

        public async Task<CustomerEntity?> GetCustomerByIdAsync(int customerId)
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFCustomers.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CustomerID == customerId && !c.IsDeleted);
            });
        }

        public async Task<CustomerEntity?> GetCustomerByIdAsync(int customerId, int agencyId)
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFCustomers.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CustomerID == customerId
                        && !c.IsDeleted
                        && (c.AgencyID == null || c.AgencyID == agencyId));
            });
        }

        /// <summary>
        /// The non-deleted customer for that LeadID. The smallest CustomerID wins.
        /// </summary>
        public async Task<CustomerEntity?> GetCustomerByLeadIdAsync(int leadId)
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFCustomers.AsNoTracking()
                    .Where(c => c.LeadID == leadId && !c.IsDeleted)
                    .OrderBy(c => c.CustomerID)
                    .FirstOrDefaultAsync();
            });
        }

        /// <summary>
        /// The smallest CustomerID for a non-deleted customer with this mobile and first name, or null.
        /// </summary>
        public Task<int?> FindByMobileAndFirstNameAsync(
            string mobile,
            string firstName,
            CancellationToken cancellationToken = default) =>
            FindByMobileAndFirstNameAsync(mobile, firstName, agencyId: null, cancellationToken);

        public async Task<int?> FindByMobileAndFirstNameAsync(
            string mobile,
            string firstName,
            int? agencyId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(mobile) || string.IsNullOrWhiteSpace(firstName))
                return null;

            var normalizedMobile = Constants.CustomerImport.DigitsOnly(mobile);
            var normalizedFirstName = firstName.Trim().ToLower();
            return await ExecuteReadAsync(async context =>
            {
                var query = context.EFCustomers.AsNoTracking()
                    .Where(c => !c.IsDeleted && c.FirstName.Trim().ToLower() == normalizedFirstName);
                if (agencyId is > 0)
                    query = query.Where(c => c.AgencyID == null || c.AgencyID == agencyId.Value);

                var candidates = await query
                    .OrderBy(c => c.CustomerID)
                    .Select(c => new { c.CustomerID, c.Phone })
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                foreach (var candidate in candidates)
                {
                    if (Constants.CustomerImport.DigitsOnly(candidate.Phone) == normalizedMobile)
                        return candidate.CustomerID;
                }

                return (int?)null;
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates customer fields one by one and stores the AssignedTo the caller resolved.
        /// The value is the assignee's AgencyUsers.UserId. CreatedByUserId is not assigned, so the stored inserter stays.
        /// A null AgencyID is filled from the signed-in agency. A stored AgencyID is kept.
        /// </summary>
        public async Task<CustomerEntity?> UpdateCustomerAsync(CustomerEntity incoming)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var existing = await context.EFCustomers
                    .FirstOrDefaultAsync(c => c.CustomerID == incoming.CustomerID && !c.IsDeleted);
                if (existing == null)
                    return null;

                existing.LeadID = incoming.LeadID;
                existing.FirstName = incoming.FirstName;
                existing.LastName = incoming.LastName;
                existing.DOB = incoming.DOB;
                existing.AnniversaryDate = incoming.AnniversaryDate;
                existing.Gender = incoming.Gender;
                existing.Phone = incoming.Phone;
                existing.Email = incoming.Email;
                existing.AddressLine1 = incoming.AddressLine1;
                existing.AddressLine2 = incoming.AddressLine2;
                existing.Country = incoming.Country;
                existing.State = incoming.State;
                existing.City = incoming.City;
                existing.ZipCode = incoming.ZipCode;
                existing.IsActive = incoming.IsActive;
                existing.SmsReminderEnabled = incoming.SmsReminderEnabled;
                existing.EmailReminderEnabled = incoming.EmailReminderEnabled;
                existing.WhatsAppReminderEnabled = incoming.WhatsAppReminderEnabled;
                existing.AssignedTo = incoming.AssignedTo;
                if (existing.AgencyID is null)
                    existing.AgencyID = incoming.AgencyID;
                existing.UpdatedOn = DateTime.UtcNow;

                await context.SaveChangesAsync();
                context.Entry(existing).State = EntityState.Detached;
                return existing;
            });
        }

        public async Task<int> UpdateCustomerTargetedAsync(CustomerUpdateRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await ExecuteWriteAsync(async context =>
            {
                var query = context.EFCustomers
                    .Where(c => c.CustomerID == request.CustomerId
                        && !c.IsDeleted
                        && (c.AgencyID == null || c.AgencyID == request.AgencyId));

                if (request.HasAssignmentChange)
                    query = query.Where(c => c.AssignedTo == request.OriginalAssignedTo);

                var now = DateTime.UtcNow;
                return await query.ExecuteUpdateAsync(setters =>
                {
                    setters
                        .SetProperty(c => c.FirstName, request.FirstName)
                        .SetProperty(c => c.LastName, request.LastName)
                        .SetProperty(c => c.DOB, request.DOB)
                        .SetProperty(c => c.AnniversaryDate, request.AnniversaryDate)
                        .SetProperty(c => c.Gender, request.Gender)
                        .SetProperty(c => c.AgencyID, c => c.AgencyID ?? request.AgencyId)
                        .SetProperty(c => c.UpdatedOn, now);

                    if (request.UpdateContacts)
                    {
                        setters
                            .SetProperty(c => c.Phone, request.Phone ?? string.Empty)
                            .SetProperty(c => c.Email, request.Email)
                            .SetProperty(c => c.AddressLine1, request.AddressLine1)
                            .SetProperty(c => c.AddressLine2, request.AddressLine2)
                            .SetProperty(c => c.Country, request.Country)
                            .SetProperty(c => c.State, request.State)
                            .SetProperty(c => c.City, request.City)
                            .SetProperty(c => c.ZipCode, request.ZipCode);
                    }

                    if (request.UpdateReminderPreferences)
                    {
                        setters
                            .SetProperty(c => c.SmsReminderEnabled, request.SmsReminderEnabled)
                            .SetProperty(c => c.EmailReminderEnabled, request.EmailReminderEnabled)
                            .SetProperty(c => c.WhatsAppReminderEnabled, request.WhatsAppReminderEnabled);
                    }

                    if (request.HasAssignmentChange)
                    {
                        setters.SetProperty(c => c.AssignedTo, request.NewAssignedTo);
                    }
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        public async Task<int> AssignCustomerAsync(int customerId, int agencyId, int? originalAssignee, int newAssignee)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var now = DateTime.UtcNow;
                return await context.EFCustomers
                    .Where(c => c.CustomerID == customerId
                        && !c.IsDeleted
                        && (c.AgencyID == null || c.AgencyID == agencyId)
                        && c.AssignedTo == originalAssignee)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(c => c.AssignedTo, newAssignee)
                        .SetProperty(c => c.UpdatedOn, now))
                    .ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        public async Task UpdateEncryptedIdAsync(int customerId, string encryptedCustomerId)
        {
            await ExecuteAsync(async context =>
            {
                var customer = await context.EFCustomers
                    .FirstOrDefaultAsync(c => c.CustomerID == customerId);
                if (customer == null)
                    return;

                customer.EncryptedCustomerId = encryptedCustomerId;
                customer.UpdatedOn = DateTime.UtcNow;
                await context.SaveChangesAsync();
            });
        }

        public async Task<int> DeleteAsync(int customerId)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var customer = await context.EFCustomers
                    .FirstOrDefaultAsync(c => c.CustomerID == customerId && !c.IsDeleted);
                if (customer == null)
                    return 0;

                customer.IsDeleted = true;
                customer.UpdatedOn = DateTime.UtcNow;
                return await context.SaveChangesAsync();
            });
        }

        public async Task<int> DeleteAsync(int customerId, int agencyId)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var customer = await context.EFCustomers
                    .FirstOrDefaultAsync(c => c.CustomerID == customerId
                        && !c.IsDeleted
                        && (c.AgencyID == null || c.AgencyID == agencyId));
                if (customer == null)
                    return 0;

                customer.IsDeleted = true;
                customer.UpdatedOn = DateTime.UtcNow;
                return await context.SaveChangesAsync();
            });
        }

        /// <summary>
        /// Activates or deactivates a customer without changing any other field.
        /// An unchanged flag still counts as success so the caller can refresh the grid.
        /// </summary>
        public async Task<int> UpdateStatusAsync(int customerId, bool isActive)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var customer = await context.EFCustomers
                    .FirstOrDefaultAsync(c => c.CustomerID == customerId && !c.IsDeleted);
                if (customer == null)
                    return 0;

                if (customer.IsActive == isActive)
                    return 1;

                customer.IsActive = isActive;
                customer.UpdatedOn = DateTime.UtcNow;
                return await context.SaveChangesAsync();
            });
        }

        public async Task<int> UpdateStatusAsync(int customerId, bool isActive, int agencyId)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var customer = await context.EFCustomers
                    .FirstOrDefaultAsync(c => c.CustomerID == customerId
                        && !c.IsDeleted
                        && (c.AgencyID == null || c.AgencyID == agencyId));
                if (customer == null)
                    return 0;

                if (customer.IsActive == isActive)
                    return 1;

                customer.IsActive = isActive;
                customer.UpdatedOn = DateTime.UtcNow;
                return await context.SaveChangesAsync();
            });
        }

        public async Task<bool> SoftDeletePolicyAsync(int policyId, int customerId)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var policy = await context.EFPolicyDetails
                    .FirstOrDefaultAsync(p => p.PolicyId == policyId && p.CustomerID == customerId && !p.IsDeleted);
                if (policy == null)
                    return false;

                policy.IsDeleted = true;
                policy.UpdatedOn = DateTime.UtcNow;
                await context.SaveChangesAsync();
                return true;
            });
        }

        public async Task UpdatePolicyDetailsAsync(PolicyDetailsEntity policyDetails)
        {
            await ExecuteAsync(async context =>
            {
                var existing = await context.EFPolicyDetails
                    .FirstOrDefaultAsync(p => p.PolicyId == policyDetails.PolicyId && p.CustomerID == policyDetails.CustomerID);
                if (existing == null)
                    return;

                existing.InsuranceTypeID = policyDetails.InsuranceTypeID;
                existing.PolicyNumber = policyDetails.PolicyNumber;
                existing.PolicyStartDate = policyDetails.PolicyStartDate;
                existing.PolicyDueDate = policyDetails.PolicyDueDate;
                existing.PolicyTermYears = policyDetails.PolicyTermYears;
                existing.Company = policyDetails.Company;
                existing.GrosssPremium = policyDetails.GrosssPremium;
                existing.NetPremium = policyDetails.NetPremium;
                existing.ODPremium = policyDetails.ODPremium;
                existing.NCB = policyDetails.NCB;
                existing.Dealer = policyDetails.Dealer;
                existing.SM = policyDetails.SM;
                existing.RenewalWhatsAppEnabled = policyDetails.RenewalWhatsAppEnabled;
                existing.IsActive = policyDetails.IsActive;
                existing.UpdatedOn = DateTime.UtcNow;

                await context.SaveChangesAsync();
            });
        }

        public async Task UpdateVehicleDetailsAsync(PolicyVehicleDetailsEntity vehicleDetails)
        {
            await ExecuteAsync(async context =>
            {
                var existing = await context.EFVehicleDetails
                    .FirstOrDefaultAsync(v => v.VehicleId == vehicleDetails.VehicleId && v.PolicyId == vehicleDetails.PolicyId);
                if (existing == null)
                    return;

                existing.Vehicleno = vehicleDetails.Vehicleno;
                existing.Make = vehicleDetails.Make;
                existing.VehicleModel = vehicleDetails.VehicleModel;
                existing.Chassiseno = vehicleDetails.Chassiseno;
                existing.Segment = vehicleDetails.Segment;
                existing.Fuel = vehicleDetails.Fuel;
                existing.PlanType = vehicleDetails.PlanType;
                existing.VehicleIDV = vehicleDetails.VehicleIDV;
                existing.UpdatedOn = DateTime.UtcNow;

                await context.SaveChangesAsync();
            });
        }

        /// <summary>Inserts the Fire risk row for a policy and returns its identity.</summary>
        public async Task<int> AddFirePolicyRiskDetails(FirePolicyRiskDetailsEntity risk)
        {
            return await ExecuteWriteAsync(async context =>
            {
                risk.CreatedOn = DateTime.UtcNow;
                risk.UpdatedOn = DateTime.UtcNow;
                await context.EFFirePolicyRiskDetails.AddAsync(risk);
                await context.SaveChangesAsync();

                int generatedId = risk.FirePolicyRiskDetailsId;
                context.Entry(risk).State = EntityState.Detached;
                return generatedId;
            });
        }

        /// <summary>Loads the Fire risk row for a policy, or null when none has been saved.</summary>
        public async Task<FirePolicyRiskDetailsEntity?> GetFirePolicyRiskDetailsByPolicyAsync(int policyId)
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFFirePolicyRiskDetails.AsNoTracking()
                    .Where(r => r.PolicyId == policyId)
                    .FirstOrDefaultAsync();
            });
        }

        /// <summary>Updates the Fire risk row found by PolicyId and keeps the original CreatedOn.</summary>
        public async Task UpdateFirePolicyRiskDetailsAsync(FirePolicyRiskDetailsEntity risk)
        {
            await ExecuteAsync(async context =>
            {
                var existing = await context.EFFirePolicyRiskDetails
                    .FirstOrDefaultAsync(r => r.PolicyId == risk.PolicyId);
                if (existing == null)
                    return;

                existing.PremisesAddress = risk.PremisesAddress;
                existing.PremisesCity = risk.PremisesCity;
                existing.PremisesPinCode = risk.PremisesPinCode;
                existing.OccupancyType = risk.OccupancyType;
                existing.ConstructionClass = risk.ConstructionClass;
                existing.BuildingAgeYears = risk.BuildingAgeYears;
                existing.FloorNumber = risk.FloorNumber;
                existing.HypothecationBank = risk.HypothecationBank;
                existing.PreviousLossHistory = risk.PreviousLossHistory;
                existing.PreviousLossDetails = risk.PreviousLossDetails;
                existing.DeductibleAmount = risk.DeductibleAmount;
                existing.BasisOfValuation = risk.BasisOfValuation;
                existing.BuildingSumInsured = risk.BuildingSumInsured;
                existing.PlantMachinerySumInsured = risk.PlantMachinerySumInsured;
                existing.StockSumInsured = risk.StockSumInsured;
                existing.FurnitureFixturesSumInsured = risk.FurnitureFixturesSumInsured;
                existing.HasHazardousGoods = risk.HasHazardousGoods;
                existing.HazardousGoodsDescription = risk.HazardousGoodsDescription;
                existing.FireProtectionMeasures = risk.FireProtectionMeasures;
                existing.HasValidFireNOC = risk.HasValidFireNOC;
                existing.DistanceToFireStationKm = risk.DistanceToFireStationKm;
                existing.IsFloaterPolicy = risk.IsFloaterPolicy;
                existing.IncludeSTFI = risk.IncludeSTFI;
                existing.IncludeEarthquake = risk.IncludeEarthquake;
                existing.IncludeTerrorism = risk.IncludeTerrorism;
                existing.UpdatedOn = DateTime.UtcNow;

                await context.SaveChangesAsync();
            });
        }

        /// <summary>Inserts the Burglary risk row for a policy and returns its identity.</summary>
        public async Task<int> AddBurglaryPolicyRiskDetails(BurglaryPolicyRiskDetailsEntity risk)
        {
            return await ExecuteWriteAsync(async context =>
            {
                risk.CreatedOn = DateTime.UtcNow;
                risk.UpdatedOn = DateTime.UtcNow;
                await context.EFBurglaryPolicyRiskDetails.AddAsync(risk);
                await context.SaveChangesAsync();

                int generatedId = risk.BurglaryPolicyRiskDetailsId;
                context.Entry(risk).State = EntityState.Detached;
                return generatedId;
            });
        }

        /// <summary>Loads the Burglary risk row for a policy, or null when none has been saved.</summary>
        public async Task<BurglaryPolicyRiskDetailsEntity?> GetBurglaryPolicyRiskDetailsByPolicyAsync(int policyId)
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFBurglaryPolicyRiskDetails.AsNoTracking()
                    .Where(r => r.PolicyId == policyId)
                    .FirstOrDefaultAsync();
            });
        }

        /// <summary>Updates the Burglary risk row found by PolicyId and keeps the original CreatedOn.</summary>
        public async Task UpdateBurglaryPolicyRiskDetailsAsync(BurglaryPolicyRiskDetailsEntity risk)
        {
            await ExecuteAsync(async context =>
            {
                var existing = await context.EFBurglaryPolicyRiskDetails
                    .FirstOrDefaultAsync(r => r.PolicyId == risk.PolicyId);
                if (existing == null)
                    return;

                existing.PremisesAddress = risk.PremisesAddress;
                existing.PremisesCity = risk.PremisesCity;
                existing.PremisesPinCode = risk.PremisesPinCode;
                existing.OccupancyType = risk.OccupancyType;
                existing.ConstructionClass = risk.ConstructionClass;
                existing.BuildingAgeYears = risk.BuildingAgeYears;
                existing.FloorNumber = risk.FloorNumber;
                existing.HypothecationBank = risk.HypothecationBank;
                existing.PreviousLossHistory = risk.PreviousLossHistory;
                existing.PreviousLossDetails = risk.PreviousLossDetails;
                existing.DeductibleAmount = risk.DeductibleAmount;
                existing.CoverageBasis = risk.CoverageBasis;
                existing.FirstLossPercentage = risk.FirstLossPercentage;
                existing.StockInTradeSumInsured = risk.StockInTradeSumInsured;
                existing.CashInSafeSumInsured = risk.CashInSafeSumInsured;
                existing.CashInTransitSumInsured = risk.CashInTransitSumInsured;
                existing.PhysicalSecurityMeasures = risk.PhysicalSecurityMeasures;
                existing.ElectronicSecuritySystems = risk.ElectronicSecuritySystems;
                existing.Has24x7SecurityGuard = risk.Has24x7SecurityGuard;
                existing.SafeMakeAndModel = risk.SafeMakeAndModel;
                existing.MaxUnoccupancyDays = risk.MaxUnoccupancyDays;
                existing.IncludeTheftExtension = risk.IncludeTheftExtension;
                existing.IncludeRSMD = risk.IncludeRSMD;
                existing.UpdatedOn = DateTime.UtcNow;

                await context.SaveChangesAsync();
            });
        }

        /// <summary>Inserts the Workmen's Compensation row for a policy and returns its identity.</summary>
        public async Task<int> AddPolicyWorkmenCompDetails(PolicyWorkmenCompDetailsEntity details)
        {
            return await ExecuteWriteAsync(async context =>
            {
                details.CreatedOn = DateTime.UtcNow;
                details.UpdatedOn = DateTime.UtcNow;
                await context.EFPolicyWorkmenCompDetails.AddAsync(details);
                await context.SaveChangesAsync();

                int generatedId = details.PolicyWorkmenCompDetailsId;
                context.Entry(details).State = EntityState.Detached;
                return generatedId;
            });
        }

        /// <summary>Loads the Workmen's Compensation row for a policy, or null when none has been saved.</summary>
        public async Task<PolicyWorkmenCompDetailsEntity?> GetPolicyWorkmenCompDetailsByPolicyAsync(int policyId)
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFPolicyWorkmenCompDetails.AsNoTracking()
                    .Where(r => r.PolicyId == policyId)
                    .FirstOrDefaultAsync();
            });
        }

        /// <summary>Updates the Workmen's Compensation row found by PolicyId and keeps the original CreatedOn.</summary>
        public async Task UpdatePolicyWorkmenCompDetailsAsync(PolicyWorkmenCompDetailsEntity details)
        {
            await ExecuteAsync(async context =>
            {
                var existing = await context.EFPolicyWorkmenCompDetails
                    .FirstOrDefaultAsync(r => r.PolicyId == details.PolicyId);
                if (existing == null)
                    return;

                existing.BusinessNature = details.BusinessNature;
                existing.WorkSiteAddress = details.WorkSiteAddress;
                existing.PolicyBasis = details.PolicyBasis;
                existing.SkilledWorkerCount = details.SkilledWorkerCount;
                existing.SkilledAnnualWages = details.SkilledAnnualWages;
                existing.UnskilledWorkerCount = details.UnskilledWorkerCount;
                existing.UnskilledAnnualWages = details.UnskilledAnnualWages;
                existing.ClericalStaffCount = details.ClericalStaffCount;
                existing.ClericalAnnualWages = details.ClericalAnnualWages;
                existing.IncludesContractWorkers = details.IncludesContractWorkers;
                existing.ContractorName = details.ContractorName;
                existing.MedicalExtensionLimit = details.MedicalExtensionLimit;
                existing.IncludeOccupationalDisease = details.IncludeOccupationalDisease;
                existing.IncludeCompressedAirTerrorism = details.IncludeCompressedAirTerrorism;
                existing.UpdatedOn = DateTime.UtcNow;

                await context.SaveChangesAsync();
            });
        }

        public async Task UpdatePolicyPaymentDetailsAsync(PolicyPaymentDetailsEntity policyPayment)
        {
            await ExecuteAsync(async context =>
            {
                var existing = await context.EFPolicyPayment
                    .FirstOrDefaultAsync(p => p.PolicyId == policyPayment.PolicyId);
                if (existing == null)
                    return;

                existing.PaymentMode = policyPayment.PaymentMode;
                existing.Transactionreferance = policyPayment.Transactionreferance;
                existing.BankName = policyPayment.BankName;
                existing.UpdatedOn = DateTime.UtcNow;

                await context.SaveChangesAsync();
            });
        }
    }
}
