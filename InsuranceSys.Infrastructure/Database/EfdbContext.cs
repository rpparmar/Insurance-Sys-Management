using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceSys.Infrastructure.Database
{
    public class EfdbContext : DbContext
    {
        public EfdbContext(DbContextOptions<EfdbContext> options) : base(options) { }        
        public DbSet<LeadEntity> EFLeads { get; set; }
        public DbSet<UsersEntity> EFUsers { get; set; }
        public DbSet<CompanyEntity> EFCompanies { get; set; }
        public DbSet<InsuranceTypeEntity> EFInsuranceTypes { get; set; }
        public DbSet<LeadStatusEntity> EFLeadStatus { get; set; }
        public DbSet<CountryEntity> EFCountries { get; set; }
        public DbSet<StateEntity> EFStates { get; set; }
        public DbSet<Mapping_Company_InsuranceType> EFMappingCompanyInsuranceType { get; set; }
        public DbSet<CustomerEntity> EFCustomers { get; set; }
        public DbSet<PolicyDetailsEntity> EFPolicyDetails { get; set; }
        public DbSet<PolicyVehicleDetailsEntity> EFVehicleDetails { get; set; }
        public DbSet<PolicyPaymentDetailsEntity> EFPolicyPayment { get; set; }
        public DbSet<FirePolicyRiskDetailsEntity> EFFirePolicyRiskDetails { get; set; }
        public DbSet<BurglaryPolicyRiskDetailsEntity> EFBurglaryPolicyRiskDetails { get; set; }
        public DbSet<PolicyWorkmenCompDetailsEntity> EFPolicyWorkmenCompDetails { get; set; }
        public DbSet<CustomerNotificationLogEntity> EFCustomerNotificationLogs { get; set; }
        public DbSet<AppLogEntity> AppLogs { get; set; }
        public DbSet<AgencyCommunicationSettingsEntity> EFAgencyCommunicationSettings { get; set; }
        public DbSet<AgencyMessageTemplateEntity> EFAgencyMessageTemplates { get; set; }
        public DbSet<DocumentFileEntity> EFDocumentFiles { get; set; }
        public DbSet<AgencyRoleEntity> EFAgencyRoles { get; set; }
        public DbSet<AgencyRolePermissionEntity> EFAgencyRolePermissions { get; set; }
        public DbSet<AgencyPermissionAuditLogEntity> EFAgencyPermissionAuditLogs { get; set; }
        public DbSet<AgencyUserRoleEntity> EFAgencyUserRoles { get; set; }
        public DbSet<AgencyUserPermissionOverrideEntity> EFAgencyUserPermissionOverrides { get; set; }
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {            
            modelBuilder.Entity<AgencyRoleEntity>(entity =>
            {
                entity.ToTable("AgencyRoles", t => t.HasCheckConstraint("CK_AgencyRoles_RoleName_NotBlank", "LEN(LTRIM(RTRIM([RoleName]))) > 0"));
                entity.HasKey(e => e.RoleId);
                entity.Property(e => e.RoleId).UseIdentityColumn();
                entity.Property(e => e.RoleName).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedOn).HasColumnType("datetime2(7)").HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.ModifiedOn).HasColumnType("datetime2(7)");
                entity.Property(e => e.RowVersion).IsRowVersion();
                entity.HasIndex(e => e.RoleName)
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0")
                    .HasDatabaseName("UX_AgencyRoles_RoleName_NotDeleted");
            });
            modelBuilder.Entity<AgencyRolePermissionEntity>(entity =>
            {
                entity.ToTable("AgencyRolePermissions");
                entity.HasKey(e => new { e.RoleId, e.PermissionCode });
                entity.Property(e => e.PermissionCode).HasMaxLength(120).IsUnicode(false).UseCollation("Latin1_General_CI_AS").IsRequired();
                entity.Property(e => e.GrantedOn).HasColumnType("datetime2(7)").HasDefaultValueSql("GETUTCDATE()");
                entity.HasOne<AgencyRoleEntity>()
                    .WithMany()
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
            modelBuilder.Entity<AgencyPermissionAuditLogEntity>(entity =>
            {
                entity.ToTable("AgencyPermissionAuditLog");
                entity.HasKey(e => e.AuditId);
                entity.Property(e => e.AuditId).UseIdentityColumn();
                entity.Property(e => e.PermissionCode).HasMaxLength(120).IsUnicode(false).UseCollation("Latin1_General_CI_AS");
                entity.Property(e => e.ActionType).HasMaxLength(50).IsUnicode(false).IsRequired();
                entity.Property(e => e.PreviousValue).HasMaxLength(500);
                entity.Property(e => e.NewValue).HasMaxLength(500);
                entity.Property(e => e.ChangedOn).HasColumnType("datetime2(7)").HasDefaultValueSql("GETUTCDATE()");
                entity.HasIndex(e => new { e.RoleId, e.ChangedOn })
                    .HasDatabaseName("IX_AgencyPermissionAuditLog_RoleId_ChangedOn");
            });
            modelBuilder.Entity<AgencyUserRoleEntity>(entity =>
            {
                entity.ToTable("AgencyUserRoles");
                entity.HasKey(e => e.UserId);
                entity.Property(e => e.UserId).ValueGeneratedNever();
                entity.Property(e => e.AssignedOn).HasColumnType("datetime2(7)").HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.ModifiedOn).HasColumnType("datetime2(7)");
                entity.Property(e => e.OverrideRevision).HasDefaultValue(0L);
                entity.Property(e => e.RowVersion).IsRowVersion();
                entity.HasIndex(e => e.RoleId).HasDatabaseName("IX_AgencyUserRoles_RoleId");
                entity.HasOne(e => e.Role)
                    .WithMany()
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
            modelBuilder.Entity<AgencyUserPermissionOverrideEntity>(entity =>
            {
                entity.ToTable("AgencyUserPermissionOverrides", t => t.HasCheckConstraint("CK_AgencyUserPermissionOverrides_PermissionCode_NotBlank", "LEN(LTRIM(RTRIM([PermissionCode]))) > 0"));
                entity.HasKey(e => new { e.UserId, e.PermissionCode });
                entity.Property(e => e.PermissionCode).HasMaxLength(120).IsUnicode(false).UseCollation("Latin1_General_CI_AS").IsRequired();
                entity.Property(e => e.CreatedOn).HasColumnType("datetime2(7)").HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.ModifiedOn).HasColumnType("datetime2(7)");
                entity.Property(e => e.RowVersion).IsRowVersion();
                entity.HasOne(e => e.Assignment)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
            modelBuilder.Entity<LeadEntity>(entity =>
            {
                entity.ToTable("LeadManagement");
                entity.Property(e => e.AgencyID).HasColumnName("AgencyID");
                entity.HasIndex(e => e.AssignedTo).HasDatabaseName("IX_LeadManagement_AssignedTo");
                entity.HasIndex(e => e.CreatedByUserId).HasDatabaseName("IX_LeadManagement_CreatedByUserId");
                entity.HasIndex(e => e.ConvertedCustomerID).HasDatabaseName("IX_LeadManagement_ConvertedCustomerID");
            });
            modelBuilder.Entity<UsersEntity>().ToTable("UsersInfo");
            modelBuilder.Entity<CompanyEntity>().ToTable("CompanyMaster");
            modelBuilder.Entity<InsuranceTypeEntity>(entity =>
            {
                entity.ToTable("InsuranceTypeMaster");
                entity.Property(e => e.IsDeleted).IsConcurrencyToken();
                entity.Property(e => e.InsuranceTypeCode).HasMaxLength(64);
                entity.Property(e => e.IconClass).HasMaxLength(128);
            });
            modelBuilder.Entity<LeadStatusEntity>().ToTable("LeadStatus");
            modelBuilder.Entity<CountryEntity>().ToTable("CountryMaster");
            modelBuilder.Entity<StateEntity>().ToTable("StateMaster");
            modelBuilder.Entity<Mapping_Company_InsuranceType>().ToTable("Mapping_Company_InsuranceType");
            modelBuilder.Entity<CustomerEntity>(entity =>
            {
                entity.ToTable("CustomersInfo");
                entity.Property(e => e.AgencyID).HasColumnName("AgencyID");
                entity.Property(e => e.SmsReminderEnabled).HasDefaultValue(true);
                entity.Property(e => e.EmailReminderEnabled).HasDefaultValue(true);
                entity.Property(e => e.WhatsAppReminderEnabled).HasDefaultValue(false);
                entity.HasIndex(e => e.AssignedTo).HasDatabaseName("IX_CustomersInfo_AssignedTo");
                entity.HasIndex(e => e.CreatedByUserId).HasDatabaseName("IX_CustomersInfo_CreatedByUserId");
            });
            modelBuilder.Entity<PolicyDetailsEntity>(entity =>
            {
                entity.ToTable("PolicyDetails");
                entity.Property(e => e.RenewalSmsEnabled).HasDefaultValue(true);
                entity.Property(e => e.RenewalEmailEnabled).HasDefaultValue(true);
                entity.Property(e => e.RenewalWhatsAppEnabled).HasDefaultValue(true);
            });
            modelBuilder.Entity<CustomerNotificationLogEntity>(entity =>
            {
                entity.ToTable("CustomerNotificationLog");
                entity.HasKey(e => e.CustomerNotificationLogId);
                entity.Property(e => e.CustomerNotificationLogId).UseIdentityColumn();
                entity.Property(e => e.Channel)
                    .HasConversion<string>()
                    .HasMaxLength(16)
                    .IsRequired();
                entity.Property(e => e.Occasion)
                    .HasConversion<string>()
                    .HasMaxLength(32)
                    .IsRequired();
                entity.Property(e => e.Status)
                    .HasConversion<string>()
                    .HasMaxLength(16)
                    .IsRequired();
                entity.Property(e => e.FailureReason).HasMaxLength(200);
                entity.Property(e => e.OccasionDate).HasColumnType("date");
                entity.Property(e => e.SentOnUtc).HasColumnType("datetime2");
                entity.Property(e => e.ProviderKey).HasMaxLength(32);
                entity.Property(e => e.ProviderMessageId).HasMaxLength(100);
                entity.HasIndex(e => new { e.CustomerId, e.PolicyId, e.Channel, e.Occasion, e.OccasionDate })
                    .IsUnique()
                    .HasDatabaseName("UX_CustomerNotificationLog_Customer_Policy_Channel_Occasion_Date");
            });            
            modelBuilder.Entity<PolicyVehicleDetailsEntity>().ToTable("VehicleDetails");
            modelBuilder.Entity<PolicyPaymentDetailsEntity>().ToTable("PolicyPayment");
            modelBuilder.Entity<FirePolicyRiskDetailsEntity>(entity =>
            {
                entity.ToTable("FirePolicyRiskDetails");
                entity.HasKey(e => e.FirePolicyRiskDetailsId);
                entity.Property(e => e.FirePolicyRiskDetailsId).UseIdentityColumn();
                entity.HasIndex(e => e.PolicyId).IsUnique();
                entity.HasOne<PolicyDetailsEntity>()
                    .WithMany()
                    .HasForeignKey(e => e.PolicyId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.Property(e => e.PremisesAddress).HasMaxLength(500).IsRequired();
                entity.Property(e => e.PremisesCity).HasMaxLength(100).IsRequired();
                entity.Property(e => e.PremisesPinCode).HasMaxLength(10).IsUnicode(false).IsRequired();
                entity.Property(e => e.OccupancyType).HasMaxLength(50).IsUnicode(false).IsRequired();
                entity.Property(e => e.ConstructionClass).HasMaxLength(50).IsUnicode(false).IsRequired();
                entity.Property(e => e.FloorNumber).HasMaxLength(20).IsUnicode(false);
                entity.Property(e => e.HypothecationBank).HasMaxLength(150);
                entity.Property(e => e.PreviousLossHistory).HasDefaultValue(false);
                entity.Property(e => e.PreviousLossDetails).HasMaxLength(500);
                entity.Property(e => e.DeductibleAmount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.BasisOfValuation).HasMaxLength(30).IsUnicode(false).IsRequired();
                entity.Property(e => e.BuildingSumInsured).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PlantMachinerySumInsured).HasColumnType("decimal(18,2)");
                entity.Property(e => e.StockSumInsured).HasColumnType("decimal(18,2)");
                entity.Property(e => e.FurnitureFixturesSumInsured).HasColumnType("decimal(18,2)");
                entity.Property(e => e.HasHazardousGoods).HasDefaultValue(false);
                entity.Property(e => e.HazardousGoodsDescription).HasMaxLength(300);
                entity.Property(e => e.FireProtectionMeasures).HasMaxLength(250);
                entity.Property(e => e.HasValidFireNOC).HasDefaultValue(false);
                entity.Property(e => e.DistanceToFireStationKm).HasColumnType("decimal(5,2)");
                entity.Property(e => e.IsFloaterPolicy).HasDefaultValue(false);
                entity.Property(e => e.IncludeSTFI).HasDefaultValue(false);
                entity.Property(e => e.IncludeEarthquake).HasDefaultValue(false);
                entity.Property(e => e.IncludeTerrorism).HasDefaultValue(false);
            });
            modelBuilder.Entity<BurglaryPolicyRiskDetailsEntity>(entity =>
            {
                entity.ToTable("BurglaryPolicyRiskDetails");
                entity.HasKey(e => e.BurglaryPolicyRiskDetailsId);
                entity.Property(e => e.BurglaryPolicyRiskDetailsId).UseIdentityColumn();
                entity.HasIndex(e => e.PolicyId).IsUnique();
                entity.HasOne<PolicyDetailsEntity>()
                    .WithMany()
                    .HasForeignKey(e => e.PolicyId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.Property(e => e.PremisesAddress).HasMaxLength(500).IsRequired();
                entity.Property(e => e.PremisesCity).HasMaxLength(100).IsRequired();
                entity.Property(e => e.PremisesPinCode).HasMaxLength(10).IsUnicode(false).IsRequired();
                entity.Property(e => e.OccupancyType).HasMaxLength(50).IsUnicode(false).IsRequired();
                entity.Property(e => e.ConstructionClass).HasMaxLength(50).IsUnicode(false).IsRequired();
                entity.Property(e => e.FloorNumber).HasMaxLength(20).IsUnicode(false);
                entity.Property(e => e.HypothecationBank).HasMaxLength(150);
                entity.Property(e => e.PreviousLossHistory).HasDefaultValue(false);
                entity.Property(e => e.PreviousLossDetails).HasMaxLength(500);
                entity.Property(e => e.DeductibleAmount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.CoverageBasis).HasMaxLength(30).IsUnicode(false).IsRequired();
                entity.Property(e => e.FirstLossPercentage).HasColumnType("decimal(5,2)");
                entity.Property(e => e.StockInTradeSumInsured).HasColumnType("decimal(18,2)");
                entity.Property(e => e.CashInSafeSumInsured).HasColumnType("decimal(18,2)");
                entity.Property(e => e.CashInTransitSumInsured).HasColumnType("decimal(18,2)");
                entity.Property(e => e.PhysicalSecurityMeasures).HasMaxLength(250).IsRequired();
                entity.Property(e => e.ElectronicSecuritySystems).HasMaxLength(250);
                entity.Property(e => e.Has24x7SecurityGuard).HasDefaultValue(false);
                entity.Property(e => e.SafeMakeAndModel).HasMaxLength(100);
                entity.Property(e => e.IncludeTheftExtension).HasDefaultValue(false);
                entity.Property(e => e.IncludeRSMD).HasDefaultValue(false);
            });
            modelBuilder.Entity<PolicyWorkmenCompDetailsEntity>(entity =>
            {
                entity.ToTable("PolicyWorkmenCompDetails");
                entity.HasKey(e => e.PolicyWorkmenCompDetailsId);
                entity.Property(e => e.PolicyWorkmenCompDetailsId).UseIdentityColumn();
                entity.HasIndex(e => e.PolicyId).IsUnique();
                entity.HasOne<PolicyDetailsEntity>()
                    .WithMany()
                    .HasForeignKey(e => e.PolicyId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.Property(e => e.BusinessNature).HasMaxLength(150).IsRequired();
                entity.Property(e => e.WorkSiteAddress).HasMaxLength(500).IsRequired();
                entity.Property(e => e.PolicyBasis).HasMaxLength(30).IsUnicode(false).IsRequired();
                entity.Property(e => e.SkilledAnnualWages).HasColumnType("decimal(18,2)");
                entity.Property(e => e.UnskilledAnnualWages).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ClericalAnnualWages).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ContractorName).HasMaxLength(200);
                entity.Property(e => e.MedicalExtensionLimit).HasColumnType("decimal(18,2)");
                entity.Property(e => e.IncludesContractWorkers).HasDefaultValue(false);
                entity.Property(e => e.IncludeOccupationalDisease).HasDefaultValue(false);
                entity.Property(e => e.IncludeCompressedAirTerrorism).HasDefaultValue(false);
            });

            modelBuilder.Entity<DocumentFileEntity>(entity =>
            {
                entity.ToTable("DocumentFiles");
                entity.HasKey(e => e.DocumentFileID);
                entity.Property(e => e.DocumentFileID).UseIdentityColumn();
                entity.Property(e => e.DocumentTypeCode).HasMaxLength(50).IsRequired();
                entity.Property(e => e.DisplayName).HasMaxLength(150).IsRequired();
                entity.Property(e => e.OriginalFileName).HasMaxLength(255).IsRequired();
                entity.Property(e => e.ObjectKey).HasMaxLength(500).IsRequired();
                entity.Property(e => e.ContentType).HasMaxLength(100).IsRequired();
                entity.Property(e => e.FileExtension).HasMaxLength(10).IsRequired();
                entity.Property(e => e.Sha256).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(e => e.UploadedOn).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.HasIndex(e => new { e.CustomerID, e.IsDeleted }).HasDatabaseName("IX_DocumentFiles_CustomerID_IsDeleted");
                entity.HasIndex(e => new { e.PolicyID, e.IsDeleted }).HasDatabaseName("IX_DocumentFiles_PolicyID_IsDeleted");
                entity.HasOne<CustomerEntity>().WithMany().HasForeignKey(e => e.CustomerID).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne<PolicyDetailsEntity>().WithMany().HasForeignKey(e => e.PolicyID).OnDelete(DeleteBehavior.NoAction);
            });
            modelBuilder.Entity<AgencyCommunicationSettingsEntity>(entity =>
            {
                entity.ToTable("AgencyCommunicationSettings");
                entity.HasKey(e => e.AgencyCommunicationSettingsId);
                entity.Property(e => e.AgencyCommunicationSettingsId).UseIdentityColumn();
                entity.Property(e => e.SmtpHost).HasMaxLength(255).IsRequired();
                entity.Property(e => e.UserName).HasMaxLength(256).IsRequired();
                entity.Property(e => e.SmtpPassword).HasColumnType("nvarchar(max)").IsRequired();
                entity.Property(e => e.Domain).HasMaxLength(255).IsRequired();
                entity.Property(e => e.UseSsl).HasDefaultValue(false);
                entity.Property(e => e.SendAsAddress).HasMaxLength(256).IsRequired();
                entity.Property(e => e.ReportingEmailAddress).HasMaxLength(500).IsRequired();
                entity.Property(e => e.SmsEnabled).HasDefaultValue(false);
                entity.Property(e => e.SmsGatewayUrl).HasMaxLength(500).IsRequired();
                entity.Property(e => e.SmsSenderId).HasMaxLength(64).IsRequired();
                entity.Property(e => e.SmsApiKeyProtected).HasColumnType("nvarchar(max)").IsRequired();
                entity.Property(e => e.SmsProviderKey).HasMaxLength(32).IsRequired().HasDefaultValue("generic");
                entity.Property(e => e.SmsProviderConfigProtected).HasColumnType("nvarchar(max)");
                entity.Property(e => e.WhatsAppEnabled).HasDefaultValue(false);
                entity.Property(e => e.WhatsAppProviderKey).HasMaxLength(32);
                entity.Property(e => e.WhatsAppSenderId).HasMaxLength(64);
                entity.Property(e => e.WhatsAppProviderConfigProtected).HasColumnType("nvarchar(max)");
            });
            modelBuilder.Entity<AgencyMessageTemplateEntity>(entity =>
            {
                entity.ToTable("AgencyMessageTemplates");
                entity.HasKey(e => e.AgencyMessageTemplateId);
                entity.Property(e => e.AgencyMessageTemplateId).UseIdentityColumn();
                entity.Property(e => e.Channel).HasMaxLength(16).IsRequired();
                entity.Property(e => e.Occasion).HasMaxLength(32).IsRequired();
                entity.Property(e => e.ProviderTemplateId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.BodyText).HasMaxLength(1000).IsRequired();
                entity.Property(e => e.VariableOrder).HasMaxLength(200).IsRequired();
                entity.Property(e => e.ProviderVariableNames).HasMaxLength(200);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.HasIndex(e => new { e.Channel, e.Occasion })
                    .IsUnique()
                    .HasFilter("[IsActive] = 1")
                    .HasDatabaseName("UX_AgencyMessageTemplates_Channel_Occasion_Active");
            });
            modelBuilder.Entity<AppLogEntity>(entity =>
            {
                entity.ToTable("AppLogs");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).UseIdentityColumn();
                entity.Property(e => e.Message).HasColumnType("nvarchar(max)");
                entity.Property(e => e.MessageTemplate).HasColumnType("nvarchar(max)");
                entity.Property(e => e.Level).HasMaxLength(16);
                entity.Property(e => e.TimeStamp).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.Exception).HasColumnType("nvarchar(max)");
                entity.Property(e => e.Properties).HasColumnType("nvarchar(max)");
            });

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                var agencyId = entityType.FindProperty(nameof(CustomerEntity.AgencyID));
                if (agencyId != null)
                    agencyId.SetColumnName(nameof(CustomerEntity.AgencyID));
            }
        }
    }
}
