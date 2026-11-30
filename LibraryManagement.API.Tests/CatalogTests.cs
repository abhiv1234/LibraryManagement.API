using LibraryManagement.API.Common;
using LibraryManagement.API.DTOs;

namespace LibraryManagement.API.Tests;

public class CatalogTests
{
    [Fact]
    public void PasswordHasher_VerifiesCorrectPassword_AndRejectsWrongOne()
    {
        var hash = PasswordHasher.Hash("Sup3r-Secret!");

        Assert.True(PasswordHasher.Verify("Sup3r-Secret!", hash));
        Assert.False(PasswordHasher.Verify("wrong", hash));
        Assert.False(PasswordHasher.Verify("anything", "not-a-valid-hash"));
    }

    [Fact]
    public async Task Book_Create_NormalisesIsbn_AndRejectsDuplicates()
    {
        using var t = new LibraryTestHost();
        var seed = await t.AddBookAsync();
        var request = new BookRequest
        {
            Title = "Clean Code",
            Isbn = "978-0-13-235088-4",
            PublishedYear = 2008,
            TotalCopies = 2,
            AuthorId = seed.AuthorId,
            CategoryId = seed.CategoryId
        };

        var created = await t.Books.CreateAsync(request);

        Assert.Equal("9780132350884", created.Isbn);
        Assert.Equal(2, created.AvailableCopies);
        await Assert.ThrowsAsync<ConflictException>(() => t.Books.CreateAsync(request));
    }

    [Fact]
    public async Task Book_Search_FiltersByTitleAndAvailability()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var available = await t.AddBookAsync(copies: 2);
        var unavailable = await t.AddBookAsync(copies: 1);
        await t.Loans.BorrowAsync(unavailable.Id, member.Id);

        var all = await t.Books.GetAllAsync(new BookQuery());
        var onlyAvailable = await t.Books.GetAllAsync(new BookQuery { AvailableOnly = true });
        var byTitle = await t.Books.GetAllAsync(new BookQuery { Search = available.Title });

        Assert.Equal(2, all.TotalCount);
        Assert.Equal(available.Id, Assert.Single(onlyAvailable.Items).Id);
        Assert.Equal(available.Id, Assert.Single(byTitle.Items).Id);
    }

    [Fact]
    public async Task Book_Update_CannotReduceCopiesBelowOnesOnLoan()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 3);
        await t.Loans.BorrowAsync(book.Id, member.Id);

        var request = new BookRequest
        {
            Title = book.Title, Isbn = book.Isbn, PublishedYear = book.PublishedYear,
            TotalCopies = 5, AuthorId = book.AuthorId, CategoryId = book.CategoryId
        };

        // Growing the stock adds the new copies to the available pool (1 is still on loan).
        var updated = await t.Books.UpdateAsync(book.Id, request);
        Assert.Equal(5, updated.TotalCopies);
        Assert.Equal(4, updated.AvailableCopies);

        // Shrinking below the copies currently on loan is refused.
        request.TotalCopies = 0;
        await Assert.ThrowsAsync<BusinessRuleException>(() => t.Books.UpdateAsync(book.Id, request));
    }

    [Fact]
    public async Task Book_Delete_IsBlockedWhileOnLoan_ThenSoftDeletes()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book.Id, member.Id);

        await Assert.ThrowsAsync<ConflictException>(() => t.Books.DeleteAsync(book.Id));

        await t.Loans.ReturnAsync(loan.Id);
        await t.Books.DeleteAsync(book.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => t.Books.GetByIdAsync(book.Id));
    }
}
