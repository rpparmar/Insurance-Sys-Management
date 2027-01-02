using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;
using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Application.Interface
{
    public interface ISubUsersService
    {
        Task<DataSet> GetSubUsersGridAsync(ImmutableDictionary<string, object> paramCollections);
        Task<AgencyUsersEntity?> GetSubUserByIdAsync(int userId, int agencyId);

        /// <summary>
        /// Active Agent sub users of one agency. Each value is the mapped AgencyUsers.UserId.
        /// When <paramref name="currentUserId"/> is an inactive or deleted Agent sub user of this agency, that person is included once.
        /// </summary>
        Task<IReadOnlyList<SubUserOptionDto>> GetActiveSubUsersAsync(int agencyId, int? currentUserId = null);

        Task<(bool Success, string Message, int? UserId)> CreateSubUserAsync(SubUserUpsertDto dto, int agencyId);
        Task<(bool Success, string Message)> UpdateSubUserAsync(SubUserUpsertDto dto, int agencyId);

        Task<bool> SoftDeleteSubUserAsync(int userId, int agencyId);
        Task<bool> SetSubUserActiveAsync(int userId, int agencyId, bool isActive);

        Task<bool> IsUsernameExistsAsync(string username, int? excludeUserId = null);

        /// <summary>
        /// Loads one employee membership row for this agency, including deleted employees. Password fields are not read.
        /// </summary>
        Task<AssignableEmployeeDto?> GetEmployeeMembershipAsync(int userId, int agencyId);

        /// <summary>
        /// Loads membership rows for the supplied employee ids in one Master query. Password fields are not read.
        /// </summary>
        Task<IReadOnlyList<AssignableEmployeeDto>> GetEmployeeMembershipsAsync(IReadOnlyCollection<int> userIds, int agencyId);
    }
}

