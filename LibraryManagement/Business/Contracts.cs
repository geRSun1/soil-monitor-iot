using System.Security.Cryptography;

namespace LibraryManagement.Business;

public static class PasswordHasher
{
    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
    }
    public static bool Verify(string password, string encoded)
    {
        var parts = encoded.Split('.');
        if (parts.Length != 2) return false;
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(parts[0]),
            100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actual, Convert.FromBase64String(parts[1]));
    }
}
public sealed class UserSession
{
    public string? LibrarianId { get; private set; }
    public string Name { get; private set; } = "";
    internal void SignIn(string id, string name) { LibrarianId = id; Name = name; }
    public void SignOut() { LibrarianId = null; Name = ""; }
    internal string RequireLogin() => LibrarianId ?? throw new InvalidOperationException("Bạn cần đăng nhập.");
}
public record Option(string Id, string Text);
public record ReceiptLine(string BookId, int Quantity);

public interface ILibraryService
{
    void Initialize();
    bool Login(string id, string password);
    void ChangePassword(string oldPassword, string newPassword);
    object Categories();
    object Books();
    object Readers();
    object Copies();
    object Receipts();
    object Loans();
    List<Option> CategoryOptions();
    List<Option> BookOptions();
    List<Option> ReaderOptions();
    List<Option> AvailableCopyOptions();
    List<ReceiptLine> ReceiptLines(long id);
    void SaveCategory(string id, string description, bool create);
    void DeleteCategory(string id);
    void SaveBook(string id, string title, string publisher, string author, string categoryId, bool create);
    void DeleteBook(string id);
    void SaveReader(string id, string name, string course, int type, bool create);
    void DeleteReader(string id);
    void SaveReceipt(long? id, DateTime date, string note, List<ReceiptLine> lines);
    void DeleteReceipt(long id);
    void SetCopyStatus(string id, int status);
    void Borrow(string copyId, string readerId, DateTime dueAt);
    void Return(long ticketId, bool damaged);
    object TopBooks(int count);
    object Outstanding(string readerId, string course, bool overdueOnly);
}
