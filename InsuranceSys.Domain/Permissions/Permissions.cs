namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// Central permission codes. Display names may change; these identifiers must stay stable.
/// </summary>
public static class Permissions
{
    /// <summary>Dashboard page and widgets.</summary>
    public static class Dashboard
    {
        /// <summary>Open the dashboard.</summary>
        public const string View = "Dashboard.View";

        /// <summary>See dashboard statistic tiles.</summary>
        public const string ViewStatistics = "Dashboard.ViewStatistics";

        /// <summary>See dashboard sales charts.</summary>
        public const string ViewSalesCharts = "Dashboard.ViewSalesCharts";

        /// <summary>See upcoming renewals and due premium.</summary>
        public const string ViewRenewals = "Dashboard.ViewRenewals";

        /// <summary>See today's lead follow-ups.</summary>
        public const string ViewFollowUps = "Dashboard.ViewFollowUps";

        /// <summary>See birthday and anniversary occasions.</summary>
        public const string ViewOccasions = "Dashboard.ViewOccasions";
    }

    /// <summary>Customer records, import, assignment, and contact details.</summary>
    public static class Customers
    {
        /// <summary>Open the customer listing.</summary>
        public const string View = "Customers.View";

        /// <summary>Create a customer.</summary>
        public const string Create = "Customers.Create";

        /// <summary>Edit a customer.</summary>
        public const string Edit = "Customers.Edit";

        /// <summary>Delete a customer.</summary>
        public const string Delete = "Customers.Delete";

        /// <summary>Import customers from a workbook.</summary>
        public const string Import = "Customers.Import";

        /// <summary>Assign a customer to a sub user.</summary>
        public const string Assign = "Customers.Assign";

        /// <summary>See customer phone, email, and address.</summary>
        public const string ViewContactDetails = "Customers.ViewContactDetails";

        /// <summary>Change customer phone, email, and address.</summary>
        public const string EditContactDetails = "Customers.EditContactDetails";

        /// <summary>Download the customer import template.</summary>
        public const string DownloadImportTemplate = "Customers.DownloadImportTemplate";

        /// <summary>Activate or deactivate a customer from the listing.</summary>
        public const string UpdateStatus = "Customers.UpdateStatus";
    }

    /// <summary>Lead records, assignment, and conversion.</summary>
    public static class Leads
    {
        /// <summary>Open the lead listing.</summary>
        public const string View = "Leads.View";

        /// <summary>Create a lead.</summary>
        public const string Create = "Leads.Create";

        /// <summary>Edit a lead.</summary>
        public const string Edit = "Leads.Edit";

        /// <summary>Delete a lead.</summary>
        public const string Delete = "Leads.Delete";

        /// <summary>Assign a lead to a sub user.</summary>
        public const string Assign = "Leads.Assign";

        /// <summary>Convert a lead to a customer.</summary>
        public const string Convert = "Leads.Convert";
    }

    /// <summary>Customer policies, premium, payment, and renewal preferences.</summary>
    public static class Policies
    {
        /// <summary>Open customer policies.</summary>
        public const string View = "Policies.View";

        /// <summary>Add a policy.</summary>
        public const string Create = "Policies.Create";

        /// <summary>Edit a policy.</summary>
        public const string Edit = "Policies.Edit";

        /// <summary>Delete a policy.</summary>
        public const string Delete = "Policies.Delete";

        /// <summary>See policy premium amounts.</summary>
        public const string ViewPremium = "Policies.ViewPremium";

        /// <summary>Change policy premium amounts.</summary>
        public const string EditPremium = "Policies.EditPremium";

        /// <summary>See policy payment details.</summary>
        public const string ViewPayment = "Policies.ViewPayment";

        /// <summary>Change policy payment details.</summary>
        public const string EditPayment = "Policies.EditPayment";

        /// <summary>Change policy and customer reminder preferences.</summary>
        public const string ManageRenewalPreferences = "Policies.ManageRenewalPreferences";
    }

    /// <summary>Customer and policy documents.</summary>
    public static class Documents
    {
        /// <summary>List documents.</summary>
        public const string View = "Documents.View";

        /// <summary>Upload documents. Shown under the Add column.</summary>
        public const string Upload = "Documents.Upload";

        /// <summary>Remove a document.</summary>
        public const string Delete = "Documents.Delete";

        /// <summary>Download or open a stored document.</summary>
        public const string Download = "Documents.Download";
    }

    /// <summary>Customer reminder sending. History review is not an employee screen.</summary>
    public static class Reminders
    {
        /// <summary>Send a reminder by email.</summary>
        public const string SendEmail = "Reminders.SendEmail";

        /// <summary>Send a reminder by SMS.</summary>
        public const string SendSMS = "Reminders.SendSMS";

        /// <summary>Send a reminder by WhatsApp.</summary>
        public const string SendWhatsApp = "Reminders.SendWhatsApp";
    }

    /// <summary>Company master.</summary>
    public static class Companies
    {
        /// <summary>Open the company listing.</summary>
        public const string View = "Companies.View";

        /// <summary>Create a company.</summary>
        public const string Create = "Companies.Create";

        /// <summary>Edit a company, including its active flag.</summary>
        public const string Edit = "Companies.Edit";

        /// <summary>Delete a company.</summary>
        public const string Delete = "Companies.Delete";
    }

    /// <summary>Insurance type master.</summary>
    public static class InsuranceTypes
    {
        /// <summary>Open the insurance type listing.</summary>
        public const string View = "InsuranceTypes.View";

        /// <summary>Create an insurance type.</summary>
        public const string Create = "InsuranceTypes.Create";

        /// <summary>Edit an insurance type, including its active flag.</summary>
        public const string Edit = "InsuranceTypes.Edit";

        /// <summary>Delete an insurance type.</summary>
        public const string Delete = "InsuranceTypes.Delete";
    }

    /// <summary>Country master.</summary>
    public static class Countries
    {
        /// <summary>Open the country listing.</summary>
        public const string View = "Countries.View";

        /// <summary>Create a country.</summary>
        public const string Create = "Countries.Create";

        /// <summary>Edit a country, including its active flag.</summary>
        public const string Edit = "Countries.Edit";

        /// <summary>Delete a country.</summary>
        public const string Delete = "Countries.Delete";
    }

    /// <summary>State master.</summary>
    public static class States
    {
        /// <summary>Open the state listing.</summary>
        public const string View = "States.View";

        /// <summary>Create a state.</summary>
        public const string Create = "States.Create";

        /// <summary>Edit a state, including its active flag.</summary>
        public const string Edit = "States.Edit";

        /// <summary>Delete a state.</summary>
        public const string Delete = "States.Delete";
    }

    /// <summary>Lead status master.</summary>
    public static class LeadStatuses
    {
        /// <summary>Open the lead status listing.</summary>
        public const string View = "LeadStatuses.View";

        /// <summary>Create a lead status.</summary>
        public const string Create = "LeadStatuses.Create";

        /// <summary>Edit a lead status, including its active flag.</summary>
        public const string Edit = "LeadStatuses.Edit";

        /// <summary>Delete a lead status.</summary>
        public const string Delete = "LeadStatuses.Delete";
    }
}
