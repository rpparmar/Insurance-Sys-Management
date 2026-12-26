namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Result of a successful object upload: the stored key, byte length, and SHA-256 hex of the content.
    /// </summary>
    /// <param name="ObjectKey">Server-generated object key.</param>
    /// <param name="SizeBytes">Number of bytes written.</param>
    /// <param name="Sha256">Lowercase SHA-256 hex of the uploaded content.</param>
    public sealed record StoredObjectInfo(string ObjectKey, long SizeBytes, string Sha256);
}
