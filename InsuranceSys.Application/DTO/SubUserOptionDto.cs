namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// One sub user an Agency Admin can map to a customer or a lead.
    /// </summary>
    public sealed class SubUserOptionDto
    {
        /// <summary>
        /// The value is the mapped AgencyUsers.UserId.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Name shown in the Sub user dropdown.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;
    }
}
