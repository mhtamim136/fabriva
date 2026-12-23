namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface ISecretProtector
    {
        string Protect(string plaintext);
        string Unprotect(string protectedValue);
    }
}
