namespace ExportDocTrackerPlatform.BLL.Services
{
    public static class RowVersionHelper
    {
        public static (bool IsValid, int StatusCode, string? Message, byte[]? Bytes) Validate(
            string? clientRowVersion,
            byte[] currentRowVersion)
        {
            if (string.IsNullOrWhiteSpace(clientRowVersion))
            {
                return (false, ServiceStatusCodes.BadRequest, "row_version is required for concurrency protection.", null);
            }

            byte[] parsed;
            try
            {
                parsed = Convert.FromBase64String(clientRowVersion.Trim());
            }
            catch (FormatException)
            {
                return (false, ServiceStatusCodes.BadRequest, "row_version must be a valid base64 string.", null);
            }

            if (parsed.Length == 0)
            {
                return (false, ServiceStatusCodes.BadRequest, "row_version cannot be empty.", null);
            }

            if (!currentRowVersion.SequenceEqual(parsed))
            {
                return (false, ServiceStatusCodes.Conflict, "This record was modified by another user. Please refresh and try again.", null);
            }

            return (true, ServiceStatusCodes.Ok, null, parsed);
        }

        public static string ToBase64(byte[]? rowVersion) =>
            rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : string.Empty;
    }
}
