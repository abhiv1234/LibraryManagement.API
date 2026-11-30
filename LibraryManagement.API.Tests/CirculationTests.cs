using LibraryManagement.API.Common;
using LibraryManagement.API.Entities;

namespace LibraryManagement.API.Tests;

public class CirculationTests
{
    [Fact]
    public async Task Borrow_DecrementsCopies_AndSetsDueDate()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 2);

        var loan = await t.Loans.BorrowAsync(book.Id, member.Id);

        Assert.Equal(LoanStatus.Active, loan.Status);
        Assert.False(loan.IsOverdue);
        Assert.InRange((loan.DueAtUtc - loan.BorrowedAtUtc).TotalDays, t.Settings.LoanDays - 0.01, t.Settings.LoanDays + 0.01);
        Assert.Equal(1, (await t.Db.Books.FindAsync(book.Id))!.AvailableCopies);
    }

    [Fact]
    public async Task Borrow_Throws_WhenNoCopiesLeft()
    {
        using var t = new LibraryTestHost();
        var first = await t.AddMemberAsync();
        var second = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);

        await t.Loans.BorrowAsync(book.Id, first.Id);

        await Assert.ThrowsAsync<ConflictException>(() => t.Loans.BorrowAsync(book.Id, second.Id));
    }

    [Fact]
    public async Task Borrow_Throws_WhenSameBookBorrowedTwice()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 3);

        await t.Loans.BorrowAsync(book.Id, member.Id);

        await Assert.ThrowsAsync<ConflictException>(() => t.Loans.BorrowAsync(book.Id, member.Id));
    }

    [Fact]
    public async Task Borrow_Throws_WhenLimitReached()
    {
        using var t = new LibraryTestHost();
        t.Settings.MaxActiveLoans = 1;
        var member = await t.AddMemberAsync();
        var book1 = await t.AddBookAsync();
        var book2 = await t.AddBookAsync();

        await t.Loans.BorrowAsync(book1.Id, member.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => t.Loans.BorrowAsync(book2.Id, member.Id));
    }

    [Fact]
    public async Task Borrow_Throws_WhenMembershipExpired()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        member.MembershipExpiresUtc = DateTime.UtcNow.AddDays(-1);
        await t.Db.SaveChangesAsync();
        var book = await t.AddBookAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => t.Loans.BorrowAsync(book.Id, member.Id));
    }

    [Fact]
    public async Task Return_OnTime_RestoresCopy_WithoutFine()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book.Id, member.Id);

        var result = await t.Loans.ReturnAsync(loan.Id);

        Assert.Equal(LoanStatus.Returned, result.Loan.Status);
        Assert.Null(result.Fine);
        Assert.Equal(1, (await t.Db.Books.FindAsync(book.Id))!.AvailableCopies);
    }

    [Fact]
    public async Task Return_Late_CreatesFine_PerStartedDay()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book.Id, member.Id);
        await t.MakeOverdueAsync(loan.Id, TimeSpan.FromDays(3) + TimeSpan.FromHours(1));

        var result = await t.Loans.ReturnAsync(loan.Id);

        Assert.NotNull(result.Fine);
        Assert.Equal(4, result.Fine!.DaysOverdue);
        Assert.Equal(4 * t.Settings.FinePerDay, result.Fine.Amount);
        Assert.False(result.Fine.IsPaid);
    }

    [Fact]
    public async Task Return_Throws_WhenAlreadyReturned()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book.Id, member.Id);
        await t.Loans.ReturnAsync(loan.Id);

        await Assert.ThrowsAsync<ConflictException>(() => t.Loans.ReturnAsync(loan.Id));
    }

    [Fact]
    public async Task UnpaidFine_BlocksBorrowing_UntilPaid()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book1 = await t.AddBookAsync();
        var book2 = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book1.Id, member.Id);
        await t.MakeOverdueAsync(loan.Id, TimeSpan.FromDays(2));
        var fine = (await t.Loans.ReturnAsync(loan.Id)).Fine!;

        await Assert.ThrowsAsync<BusinessRuleException>(() => t.Loans.BorrowAsync(book2.Id, member.Id));

        var paid = await t.Fines.PayAsync(fine.Id, member.Id, isStaff: false);
        Assert.True(paid.IsPaid);

        var next = await t.Loans.BorrowAsync(book2.Id, member.Id);
        Assert.Equal(LoanStatus.Active, next.Status);
    }

    [Fact]
    public async Task Fine_CannotBePaidByAnotherMember()
    {
        using var t = new LibraryTestHost();
        var owner = await t.AddMemberAsync();
        var other = await t.AddMemberAsync();
        var book = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book.Id, owner.Id);
        await t.MakeOverdueAsync(loan.Id, TimeSpan.FromDays(2));
        var fine = (await t.Loans.ReturnAsync(loan.Id)).Fine!;

        await Assert.ThrowsAsync<ForbiddenException>(() => t.Fines.PayAsync(fine.Id, other.Id, isStaff: false));
    }

    [Fact]
    public async Task Borrow_Throws_WhenMemberHasOverdueLoan()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book1 = await t.AddBookAsync();
        var book2 = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book1.Id, member.Id);
        await t.MakeOverdueAsync(loan.Id, TimeSpan.FromDays(1));

        await Assert.ThrowsAsync<BusinessRuleException>(() => t.Loans.BorrowAsync(book2.Id, member.Id));
    }

    [Fact]
    public async Task Renew_ExtendsDueDate_UntilMaxRenewals()
    {
        using var t = new LibraryTestHost();
        t.Settings.MaxRenewals = 1;
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book.Id, member.Id);

        var renewed = await t.Loans.RenewAsync(loan.Id, member.Id, isStaff: false);

        Assert.Equal(1, renewed.RenewalCount);
        Assert.Equal(loan.DueAtUtc.AddDays(t.Settings.LoanDays), renewed.DueAtUtc);
        await Assert.ThrowsAsync<BusinessRuleException>(() => t.Loans.RenewAsync(loan.Id, member.Id, isStaff: false));
    }

    [Fact]
    public async Task Renew_Throws_ForAnotherMembersLoan()
    {
        using var t = new LibraryTestHost();
        var owner = await t.AddMemberAsync();
        var other = await t.AddMemberAsync();
        var book = await t.AddBookAsync();
        var loan = await t.Loans.BorrowAsync(book.Id, owner.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => t.Loans.RenewAsync(loan.Id, other.Id, isStaff: false));
    }

    [Fact]
    public async Task Renew_Throws_WhenAnotherMemberHasReserved()
    {
        using var t = new LibraryTestHost();
        var owner = await t.AddMemberAsync();
        var waiting = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);
        var loan = await t.Loans.BorrowAsync(book.Id, owner.Id);
        await t.Reservations.ReserveAsync(book.Id, waiting.Id);

        await Assert.ThrowsAsync<ConflictException>(() => t.Loans.RenewAsync(loan.Id, owner.Id, isStaff: false));
    }

    [Fact]
    public async Task Loans_AreScopedToTheRequester_UnlessStaff()
    {
        using var t = new LibraryTestHost();
        var alice = await t.AddMemberAsync();
        var bob = await t.AddMemberAsync();
        await t.Loans.BorrowAsync((await t.AddBookAsync()).Id, alice.Id);
        await t.Loans.BorrowAsync((await t.AddBookAsync()).Id, bob.Id);

        var asMember = await t.Loans.GetAllAsync(new DTOs.LoanQuery(), alice.Id, isStaff: false);
        var asStaff = await t.Loans.GetAllAsync(new DTOs.LoanQuery(), alice.Id, isStaff: true);

        Assert.Equal(1, asMember.TotalCount);
        Assert.Equal(2, asStaff.TotalCount);
    }
}
