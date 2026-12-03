using System.Data;
using LibraryManagement.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Business;

public sealed class LibraryService(IDbContextFactory<LibraryDbContext> factory, UserSession session) : ILibraryService
{
    private LibraryDbContext Open()
    {
        session.RequireLogin();
        return factory.CreateDbContext();
    }
    private static string Required(string value, string label)
    {
        value = value.Trim();
        if (value.Length == 0 || value.Length > 200)
            throw new InvalidOperationException(label + " phải có từ 1 đến 200 ký tự.");
        return value;
    }
    private static string Code(string value) => Required(value, "Mã").ToUpperInvariant();
    private static T Found<T>(T? item) where T : class =>
        item ?? throw new InvalidOperationException("Không tìm thấy dữ liệu. Hãy tải lại danh sách.");

    public void Initialize()
    {
        using var db = factory.CreateDbContext();
        db.Database.EnsureCreated();
        if (!db.Librarians.Any())
        {
            db.Librarians.Add(new Librarian { Id = "ADMIN", Name = "Quản trị thư viện",
                PasswordHash = PasswordHasher.Hash("Admin@123") });
            db.SaveChanges();
        }
    }
    public bool Login(string id, string password)
    {
        session.SignOut();
        using var db = factory.CreateDbContext();
        var user = db.Librarians.Find(id.Trim().ToUpperInvariant());
        if (user == null || !PasswordHasher.Verify(password, user.PasswordHash)) return false;
        session.SignIn(user.Id, user.Name);
        return true;
    }
    public void ChangePassword(string oldPassword, string newPassword)
    {
        using var db = Open();
        var user = Found(db.Librarians.Find(session.RequireLogin()));
        if (!PasswordHasher.Verify(oldPassword, user.PasswordHash)) throw new InvalidOperationException("Mật khẩu cũ sai.");
        if (newPassword.Length < 8) throw new InvalidOperationException("Mật khẩu mới cần ít nhất 8 ký tự.");
        user.PasswordHash = PasswordHasher.Hash(newPassword);
        db.SaveChanges();
    }
    public object Categories()
    {
        using var db = Open();
        return db.Categories.OrderBy(x => x.Id).Select(x => new { Ma = x.Id, MoTa = x.Description }).ToList();
    }
    public object Books()
    {
        using var db = Open();
        return db.Books.OrderBy(x => x.Id).Select(x => new { Ma = x.Id, TieuDe = x.Title,
            NhaXuatBan = x.Publisher, TacGia = x.Author, MaLoai = x.CategoryId, SoLuong = x.Copies.Count }).ToList();
    }
    public object Readers()
    {
        using var db = Open();
        return db.Readers.OrderBy(x => x.Id).ToList().Select(x => new { Ma = x.Id, Ten = x.Name,
            Loai = x.Type == ReaderType.Student ? "Sinh viên" : "Cán bộ/giáo viên", KhoaHoc = x.Course }).ToList();
    }
    public object Copies()
    {
        using var db = Open();
        return db.BookCopies.OrderBy(x => x.BookId).ThenBy(x => x.Id).ToList()
            .Select(x => new { Ma = x.Id, MaSach = x.BookId,
                TinhTrang = x.Status switch { CopyStatus.Available => "Còn trong thư viện", CopyStatus.Borrowed => "Đang mượn", _ => "Hỏng" } }).ToList();
    }
    public object Receipts()
    {
        using var db = Open();
        return db.ImportReceipts.OrderByDescending(x => x.Id).Select(x => new { Ma = x.Id, NgayNhap = x.ImportedAt,
            ThuThu = x.LibrarianId, GhiChu = x.Note, SoLuong = x.Details.Sum(d => d.Quantity) }).ToList();
    }
    public object Loans()
    {
        using var db = Open();
        return db.BorrowTickets.Include(x => x.BookCopy).ThenInclude(x => x.Book).OrderByDescending(x => x.Id)
            .ToList().Select(x => new { Ma = x.Id, MaBanSao = x.BookCopyId, TieuDe = x.BookCopy.Book.Title,
                MaDocGia = x.ReaderId, ThuThu = x.LibrarianId, NgayMuon = x.BorrowedAt, HanTra = x.DueAt,
                NgayTra = x.ReturnedAt, TinhTrang = x.Status == LoanStatus.Borrowing ? "Đang mượn" : "Đã trả" }).ToList();
    }
    public List<Option> CategoryOptions()
    {
        using var db = Open();
        return db.Categories.OrderBy(x => x.Id).Select(x => new Option(x.Id, x.Id + " - " + x.Description)).ToList();
    }
    public List<Option> BookOptions()
    {
        using var db = Open();
        return db.Books.OrderBy(x => x.Id).Select(x => new Option(x.Id, x.Id + " - " + x.Title)).ToList();
    }
    public List<Option> ReaderOptions()
    {
        using var db = Open();
        return db.Readers.OrderBy(x => x.Id).Select(x => new Option(x.Id, x.Id + " - " + x.Name)).ToList();
    }
    public List<Option> AvailableCopyOptions()
    {
        using var db = Open();
        return db.BookCopies.Where(x => x.Status == CopyStatus.Available).OrderBy(x => x.BookId)
            .Select(x => new Option(x.Id, x.Book.Title + " - " + x.Id)).ToList();
    }
    public List<ReceiptLine> ReceiptLines(long id)
    {
        using var db = Open();
        return db.ReceiptDetails.Where(x => x.ImportReceiptId == id).Select(x => new ReceiptLine(x.BookId, x.Quantity)).ToList();
    }
    public void SaveCategory(string id, string description, bool create)
    {
        using var db = Open();
        id = Code(id);
        if (create && db.Categories.Any(x => x.Id == id)) throw new InvalidOperationException("Mã loại đã tồn tại.");
        var item = create ? new Category { Id = id } : Found(db.Categories.Find(id));
        item.Description = Required(description, "Mô tả");
        if (create) db.Categories.Add(item);
        db.SaveChanges();
    }
    public void DeleteCategory(string id)
    {
        using var db = Open();
        if (db.Books.Any(x => x.CategoryId == id)) throw new InvalidOperationException("Loại đang có đầu sách.");
        db.Categories.Remove(Found(db.Categories.Find(id)));
        db.SaveChanges();
    }
    public void SaveBook(string id, string title, string publisher, string author, string categoryId, bool create)
    {
        using var db = Open();
        id = Code(id);
        if (create && db.Books.Any(x => x.Id == id)) throw new InvalidOperationException("Mã sách đã tồn tại.");
        Found(db.Categories.Find(categoryId));
        var item = create ? new Book { Id = id } : Found(db.Books.Find(id));
        item.Title = Required(title, "Tiêu đề");
        item.Publisher = Required(publisher, "Nhà xuất bản");
        item.Author = Required(author, "Tác giả");
        item.CategoryId = categoryId;
        if (create) db.Books.Add(item);
        db.SaveChanges();
    }
    public void DeleteBook(string id)
    {
        using var db = Open();
        if (db.BookCopies.Any(x => x.BookId == id) || db.ReceiptDetails.Any(x => x.BookId == id))
            throw new InvalidOperationException("Chỉ xóa đầu sách chưa từng nhập bản sao.");
        db.Books.Remove(Found(db.Books.Find(id)));
        db.SaveChanges();
    }
    public void SaveReader(string id, string name, string course, int type, bool create)
    {
        using var db = Open();
        id = Code(id);
        if (!Enum.IsDefined((ReaderType)type)) throw new InvalidOperationException("Loại độc giả không hợp lệ.");
        if (create && db.Readers.Any(x => x.Id == id)) throw new InvalidOperationException("Mã độc giả đã tồn tại.");
        var item = create ? new Reader { Id = id } : Found(db.Readers.Find(id));
        item.Name = Required(name, "Tên");
        item.Course = course.Trim();
        if (item.Course.Length > 200) throw new InvalidOperationException("Khóa học quá dài.");
        item.Type = (ReaderType)type;
        if (create) db.Readers.Add(item);
        db.SaveChanges();
    }
    public void DeleteReader(string id)
    {
        using var db = Open();
        if (db.BorrowTickets.Any(x => x.ReaderId == id)) throw new InvalidOperationException("Độc giả đã từng mượn sách.");
        db.Readers.Remove(Found(db.Readers.Find(id)));
        db.SaveChanges();
    }

    // Phiếu nhập và các bản sao được thay đổi trong cùng transaction.
    // Khi sửa/xóa, chỉ cho phép các bản sao chưa có lịch sử mượn.
    public void SaveReceipt(long? id, DateTime date, string note, List<ReceiptLine> lines)
    {
        using var db = Open();
        using var tx = db.Database.BeginTransaction(IsolationLevel.Serializable);
        if (date.Date > DateTime.Today) throw new InvalidOperationException("Ngày nhập không được ở tương lai.");
        if (lines.Count == 0 || lines.Any(l => l.Quantity < 1 || l.Quantity > 1000))
            throw new InvalidOperationException("Phiếu cần đầu sách và số lượng 1–1000 mỗi dòng.");
        if (lines.Select(l => l.BookId).Distinct().Count() != lines.Count)
            throw new InvalidOperationException("Không nhập trùng đầu sách trong một phiếu.");
        foreach (var line in lines) Found(db.Books.Find(line.BookId));
        if (note.Length > 500) throw new InvalidOperationException("Ghi chú tối đa 500 ký tự.");
        var receipt = id.HasValue ? Found(db.ImportReceipts.Include(r => r.Details).SingleOrDefault(r => r.Id == id))
            : new ImportReceipt { LibrarianId = session.RequireLogin() };
        if (id.HasValue) RemoveReceiptCopies(db, receipt);
        receipt.ImportedAt = date.Date;
        receipt.Note = note.Trim();
        if (!id.HasValue) db.ImportReceipts.Add(receipt);
        foreach (var line in lines)
        {
            var detail = new ReceiptDetail { BookId = line.BookId, Quantity = line.Quantity, ImportReceipt = receipt };
            db.ReceiptDetails.Add(detail);
            for (int i = 0; i < line.Quantity; i++)
                db.BookCopies.Add(new BookCopy { Id = Guid.NewGuid().ToString("N"), BookId = line.BookId,
                    ReceiptDetail = detail, Status = CopyStatus.Available });
        }
        db.SaveChanges();
        tx.Commit();
    }
    private static void RemoveReceiptCopies(LibraryDbContext db, ImportReceipt receipt)
    {
        var copies = db.BookCopies.Where(c => c.ReceiptDetail.ImportReceiptId == receipt.Id).ToList();
        var ids = copies.Select(c => c.Id).ToList();
        if (db.BorrowTickets.Any(t => ids.Contains(t.BookCopyId)))
            throw new InvalidOperationException("Phiếu có bản sao đã từng mượn, không thể sửa/xóa.");
        db.BookCopies.RemoveRange(copies);
        db.ReceiptDetails.RemoveRange(receipt.Details);
        db.SaveChanges();
    }
    public void DeleteReceipt(long id)
    {
        using var db = Open();
        using var tx = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var receipt = Found(db.ImportReceipts.Include(r => r.Details).SingleOrDefault(r => r.Id == id));
        RemoveReceiptCopies(db, receipt);
        db.ImportReceipts.Remove(receipt);
        db.SaveChanges();
        tx.Commit();
    }
    public void SetCopyStatus(string id, int status)
    {
        using var db = Open();
        using var tx = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var copy = Found(db.BookCopies.Find(id));
        if (copy.Status == CopyStatus.Borrowed || db.BorrowTickets.Any(t => t.BookCopyId == id && t.Status == LoanStatus.Borrowing))
            throw new InvalidOperationException("Bản sao đang mượn, hãy thực hiện trả sách.");
        if (status != (int)CopyStatus.Available && status != (int)CopyStatus.Damaged)
            throw new InvalidOperationException("Tình trạng không hợp lệ.");
        copy.Status = (CopyStatus)status;
        db.SaveChanges();
        tx.Commit();
    }
    public void Borrow(string copyId, string readerId, DateTime dueAt)
    {
        using var db = Open();
        // SQLite lấy khóa ghi ngay khi bắt đầu transaction, ngăn hai phiên cùng cho mượn.
        using var tx = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var copy = Found(db.BookCopies.Find(copyId));
        Found(db.Readers.Find(readerId));
        if (copy.Status != CopyStatus.Available) throw new InvalidOperationException("Bản sao không sẵn sàng.");
        if (db.BorrowTickets.Count(t => t.ReaderId == readerId && t.Status == LoanStatus.Borrowing) >= 3)
            throw new InvalidOperationException("Độc giả đã mượn 3 cuốn chưa trả.");
        var today = DateTime.Today;
        if (dueAt.Date < today || dueAt.Date > today.AddDays(14))
            throw new InvalidOperationException("Hạn trả phải từ hôm nay đến tối đa 14 ngày.");
        copy.Status = CopyStatus.Borrowed;
        db.BorrowTickets.Add(new BorrowTicket { BookCopyId = copyId, ReaderId = readerId,
            LibrarianId = session.RequireLogin(), BorrowedAt = today, DueAt = dueAt.Date, Status = LoanStatus.Borrowing });
        db.SaveChanges();
        tx.Commit();
    }
    public void Return(long ticketId, bool damaged)
    {
        using var db = Open();
        using var tx = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var ticket = Found(db.BorrowTickets.Include(t => t.BookCopy).SingleOrDefault(t => t.Id == ticketId));
        if (ticket.Status != LoanStatus.Borrowing) throw new InvalidOperationException("Phiếu đã trả.");
        ticket.ReturnedAt = DateTime.Today;
        ticket.Status = LoanStatus.Returned;
        ticket.BookCopy.Status = damaged ? CopyStatus.Damaged : CopyStatus.Available;
        db.SaveChanges();
        tx.Commit();
    }
    public object TopBooks(int count)
    {
        using var db = Open();
        if (count < 1 || count > 1000) throw new InvalidOperationException("Số lượng thống kê từ 1 đến 1000.");
        return db.Books.Select(b => new { MaSach = b.Id, TieuDe = b.Title,
            LuotMuon = db.BorrowTickets.Count(t => t.BookCopy.BookId == b.Id) })
            .Where(b => b.LuotMuon > 0).OrderByDescending(b => b.LuotMuon).ThenBy(b => b.MaSach).Take(count).ToList();
    }
    public object Outstanding(string readerId, string course, bool overdueOnly)
    {
        using var db = Open();
        var query = db.BorrowTickets.Where(t => t.Status == LoanStatus.Borrowing);
        if (!string.IsNullOrWhiteSpace(readerId)) query = query.Where(t => t.ReaderId.Contains(readerId.Trim()));
        if (!string.IsNullOrWhiteSpace(course)) query = query.Where(t => t.Reader.Course.Contains(course.Trim()));
        if (overdueOnly) query = query.Where(t => t.DueAt < DateTime.Today);
        return query.OrderBy(t => t.ReaderId).ThenBy(t => t.DueAt)
            .Select(t => new { MaDocGia = t.ReaderId, Ten = t.Reader.Name, KhoaHoc = t.Reader.Course,
                MaBanSao = t.BookCopyId, TieuDe = t.BookCopy.Book.Title, NgayMuon = t.BorrowedAt, HanTra = t.DueAt }).ToList();
    }
}
