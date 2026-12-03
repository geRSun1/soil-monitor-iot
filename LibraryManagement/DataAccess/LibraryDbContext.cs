using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.DataAccess;

public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookCopy> BookCopies => Set<BookCopy>();
    public DbSet<Reader> Readers => Set<Reader>();
    public DbSet<Librarian> Librarians => Set<Librarian>();
    public DbSet<ImportReceipt> ImportReceipts => Set<ImportReceipt>();
    public DbSet<ReceiptDetail> ReceiptDetails => Set<ReceiptDetail>();
    public DbSet<BorrowTicket> BorrowTickets => Set<BorrowTicket>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Restrict bảo toàn chứng từ và lịch sử. Service phải kiểm tra trước khi xóa.
        foreach (var entity in model.Model.GetEntityTypes())
            foreach (var foreignKey in entity.GetForeignKeys())
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        model.Entity<Book>().Ignore(b => b.Quantity);
        model.Entity<BorrowTicket>().HasIndex(b => new { b.ReaderId, b.Status });
        model.Entity<BorrowTicket>().HasIndex(b => new { b.BookCopyId, b.Status })
            .IsUnique().HasFilter("\"Status\" = 0");
        model.Entity<BookCopy>().Property(b => b.Status).HasConversion<int>();
        model.Entity<BorrowTicket>().Property(b => b.Status).HasConversion<int>();
    }
}
