namespace LibraryManagement.DataAccess;

public enum CopyStatus { Available, Borrowed, Damaged }
public enum ReaderType { Student, Teacher }
public enum LoanStatus { Borrowing, Returned }

public class Category
{
    public string Id { get; set; } = "";
    public string Description { get; set; } = "";
}
public class Book
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string Author { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public Category Category { get; set; } = null!;
    public List<BookCopy> Copies { get; set; } = [];
    // Số lượng được tính từ bản sao để luôn khớp với các lần nhập sách.
    public int Quantity => Copies.Count;
}
public class BookCopy
{
    public string Id { get; set; } = "";
    public string BookId { get; set; } = "";
    public Book Book { get; set; } = null!;
    public CopyStatus Status { get; set; }
    public long ReceiptDetailId { get; set; }
    public ReceiptDetail ReceiptDetail { get; set; } = null!;
}
public class Reader
{
    public string Id { get; set; } = "";
    public ReaderType Type { get; set; }
    public string Name { get; set; } = "";
    public string Course { get; set; } = "";
}
public class Librarian
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}
public class ImportReceipt
{
    public long Id { get; set; }
    public DateTime ImportedAt { get; set; }
    public string LibrarianId { get; set; } = "";
    public Librarian Librarian { get; set; } = null!;
    public string Note { get; set; } = "";
    public List<ReceiptDetail> Details { get; set; } = [];
}
public class ReceiptDetail
{
    public long Id { get; set; }
    public long ImportReceiptId { get; set; }
    public ImportReceipt ImportReceipt { get; set; } = null!;
    public string BookId { get; set; } = "";
    public Book Book { get; set; } = null!;
    public int Quantity { get; set; }
}
public class BorrowTicket
{
    public long Id { get; set; }
    public string BookCopyId { get; set; } = "";
    public BookCopy BookCopy { get; set; } = null!;
    public string ReaderId { get; set; } = "";
    public Reader Reader { get; set; } = null!;
    public string LibrarianId { get; set; } = "";
    public Librarian Librarian { get; set; } = null!;
    public DateTime BorrowedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public LoanStatus Status { get; set; }
}
