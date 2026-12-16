namespace Core.Models
{
    // Simple result so the UI can show a clear message instead of crashing.
    public record ServiceResult(bool Success, string? Error = null)
    {
        public static ServiceResult Ok() => new(true);
        public static ServiceResult Fail(string error) => new(false, error);
    }
}
