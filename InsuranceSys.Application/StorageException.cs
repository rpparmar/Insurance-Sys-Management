using InsuranceSys.Application.Constants;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Thrown when the object-storage provider fails. The message is generic and never includes a credential or a signed URL.
    /// </summary>
    public sealed class StorageException : Exception
    {
        /// <summary>Creates a storage failure with the generic caller-facing message.</summary>
        public StorageException()
            : base(ObjectStorageConstants.OperationFailedMessage)
        {
        }

        /// <summary>Creates a storage failure with the generic caller-facing message and the provider exception.</summary>
        /// <param name="innerException">Provider or network failure. Logged by the storage implementation, not returned to the caller.</param>
        public StorageException(Exception innerException)
            : base(ObjectStorageConstants.OperationFailedMessage, innerException)
        {
        }
    }
}
