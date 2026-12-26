using System.Security.Cryptography;

namespace InsuranceSys.Infrastructure.Storage
{
    /// <summary>
    /// Read-only wrapper that counts bytes and computes SHA-256 as the inner stream is consumed.
    /// </summary>
    internal sealed class HashingReadStream : Stream
    {
        #region Fields & Constants

        private readonly Stream _inner;
        private readonly bool _leaveOpen;
        private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private long _bytesRead;
        private bool _hashFinalized;
        private string? _hashHex;

        #endregion

        #region Constructor

        /// <summary>Wraps <paramref name="inner"/> and hashes every byte that is read.</summary>
        public HashingReadStream(Stream inner, bool leaveOpen)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _leaveOpen = leaveOpen;
        }

        #endregion

        #region Properties

        /// <summary>Bytes read through this wrapper so far.</summary>
        public long BytesRead => _bytesRead;

        /// <inheritdoc />
        public override bool CanRead => _inner.CanRead;

        /// <inheritdoc />
        public override bool CanSeek => false;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => _inner.CanSeek ? _inner.Length - _inner.Position + _bytesRead : throw new NotSupportedException();

        /// <inheritdoc />
        public override long Position
        {
            get => _bytesRead;
            set => throw new NotSupportedException();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the lowercase SHA-256 hex of every byte read so far. Further reads are not expected after this call.
        /// </summary>
        public string GetHashHex()
        {
            if (_hashFinalized)
                return _hashHex ?? string.Empty;

            _hashHex = Convert.ToHexString(_hash.GetHashAndReset()).ToLowerInvariant();
            _hashFinalized = true;
            return _hashHex;
        }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = _inner.Read(buffer, offset, count);
            AppendHash(buffer.AsSpan(offset, read));
            return read;
        }

        /// <inheritdoc />
        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            var read = await _inner.ReadAsync(buffer.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);
            AppendHash(buffer.AsSpan(offset, read));
            return read;
        }

        /// <inheritdoc />
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await _inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            AppendHash(buffer.Span[..read]);
            return read;
        }

        /// <inheritdoc />
        public override void Flush() => _inner.Flush();

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        #endregion

        #region Private Helpers

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hash.Dispose();
                if (!_leaveOpen)
                    _inner.Dispose();
            }

            base.Dispose(disposing);
        }

        private void AppendHash(ReadOnlySpan<byte> data)
        {
            if (data.Length == 0)
                return;

            _hash.AppendData(data);
            _bytesRead += data.Length;
        }

        #endregion
    }
}
