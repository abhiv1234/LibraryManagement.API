using LibraryManagement.API.Common;
using LibraryManagement.API.Data;
using LibraryManagement.API.Entities;
using LibraryManagement.API.Repositories.Implementations;
using LibraryManagement.API.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryManagement.API.Tests;

/// <summary>Wires the real services to an isolated in-memory database for each test.</summary>
public sealed class LibraryTestHost : IDisposable
{
    private int _counter;

    public LibrarySettings Settings { get; } = new();
    public LibraryDbContext Db { get; }
    public ReservationService Reservations { get; }
    public LoanService Loans { get; }
    public FineService Fines { get; }
    public BookService Books { get; }

    public LibraryTestHost()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        Db = new LibraryDbContext(options);

        // Services read Settings lazily through IOptions, so tests can tweak Settings before calling them.
        var settings = Options.Create(Settings);

        Reservations = new ReservationService(
            new GenericRepository<Reservation>(Db), new GenericRepository<Book>(Db),
            new GenericRepository<Member>(Db), new GenericRepository<Loan>(Db), settings);

        Loans = new LoanService(
            new GenericRepository<Loan>(Db), new GenericRepository<Book>(Db), new GenericRepository<Member>(Db),
            new GenericRepository<Fine>(Db), new GenericRepository<Reservation>(Db), Reservations, settings);

        Fines = new FineService(new GenericRepository<Fine>(Db));

        Books = new BookService(
            new BookRepository(Db), new GenericRepository<Author>(Db), new GenericRepository<Category>(Db),
            new GenericRepository<Loan>(Db), new GenericRepository<Reservation>(Db));
    }

    public async Task<Member> AddMemberAsync(string role = Constants.Roles.Member)
    {
        var n = ++_counter;
        var member = new Member
        {
            FullName = $"Member {n}",
            Email = $"member{n}@test.local",
            PasswordHash = "not-used",
            Role = role,
            MembershipStartUtc = DateTime.UtcNow,
            MembershipExpiresUtc = DateTime.UtcNow.AddYears(1)
        };
        Db.Members.Add(member);
        await Db.SaveChangesAsync();
        return member;
    }

    public async Task<Book> AddBookAsync(int copies = 1)
    {
        var n = ++_counter;
        var author = new Author { Name = $"Author {n}" };
        var category = new Category { Name = $"Category {n}" };
        var book = new Book
        {
            Title = $"Book {n}",
            Isbn = $"978000000{n:D4}",
            PublishedYear = 2020,
            TotalCopies = copies,
            AvailableCopies = copies,
            Author = author,
            Category = category
        };
        Db.Books.Add(book);
        await Db.SaveChangesAsync();
        return book;
    }

    /// <summary>Moves a loan's due date into the past so it is overdue.</summary>
    public async Task MakeOverdueAsync(int loanId, TimeSpan overdueBy)
    {
        var loan = await Db.Loans.FindAsync(loanId) ?? throw new InvalidOperationException("Loan not found.");
        loan.DueAtUtc = DateTime.UtcNow - overdueBy;
        await Db.SaveChangesAsync();
    }

    public void Dispose() => Db.Dispose();
}
