using LibraryManagement.API.Common;
using LibraryManagement.API.Entities;

namespace LibraryManagement.API.Tests;

public class ReservationTests
{
    [Fact]
    public async Task Reserve_Throws_WhenCopyIsAvailable()
    {
        using var t = new LibraryTestHost();
        var member = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);

        await Assert.ThrowsAsync<BusinessRuleException>(() => t.Reservations.ReserveAsync(book.Id, member.Id));
    }

    [Fact]
    public async Task Reserve_QueuesMembers_InOrder()
    {
        using var t = new LibraryTestHost();
        var holder = await t.AddMemberAsync();
        var first = await t.AddMemberAsync();
        var second = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);
        await t.Loans.BorrowAsync(book.Id, holder.Id);

        var r1 = await t.Reservations.ReserveAsync(book.Id, first.Id);
        var r2 = await t.Reservations.ReserveAsync(book.Id, second.Id);

        Assert.Equal(1, r1.QueuePosition);
        Assert.Equal(2, r2.QueuePosition);
    }

    [Fact]
    public async Task Reserve_Throws_ForDuplicateOpenReservation()
    {
        using var t = new LibraryTestHost();
        var holder = await t.AddMemberAsync();
        var waiting = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);
        await t.Loans.BorrowAsync(book.Id, holder.Id);
        await t.Reservations.ReserveAsync(book.Id, waiting.Id);

        await Assert.ThrowsAsync<ConflictException>(() => t.Reservations.ReserveAsync(book.Id, waiting.Id));
    }

    [Fact]
    public async Task Return_HoldsCopyForFirstInQueue_AndBlocksOthers()
    {
        using var t = new LibraryTestHost();
        var holder = await t.AddMemberAsync();
        var waiting = await t.AddMemberAsync();
        var walkIn = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);
        var loan = await t.Loans.BorrowAsync(book.Id, holder.Id);
        var reservation = await t.Reservations.ReserveAsync(book.Id, waiting.Id);

        await t.Loans.ReturnAsync(loan.Id);

        var ready = await t.Db.Reservations.FindAsync(reservation.Id);
        Assert.Equal(ReservationStatus.Ready, ready!.Status);
        Assert.NotNull(ready.ExpiresAtUtc);

        // The copy is on the shelf but promised to the waiting member.
        await Assert.ThrowsAsync<ConflictException>(() => t.Loans.BorrowAsync(book.Id, walkIn.Id));

        // The member who reserved can take it, which fulfils the reservation.
        await t.Loans.BorrowAsync(book.Id, waiting.Id);
        Assert.Equal(ReservationStatus.Fulfilled, (await t.Db.Reservations.FindAsync(reservation.Id))!.Status);
    }

    [Fact]
    public async Task Cancel_ReadyReservation_PassesCopyToNextInQueue()
    {
        using var t = new LibraryTestHost();
        var holder = await t.AddMemberAsync();
        var first = await t.AddMemberAsync();
        var second = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);
        var loan = await t.Loans.BorrowAsync(book.Id, holder.Id);
        var r1 = await t.Reservations.ReserveAsync(book.Id, first.Id);
        var r2 = await t.Reservations.ReserveAsync(book.Id, second.Id);
        await t.Loans.ReturnAsync(loan.Id);

        await t.Reservations.CancelAsync(r1.Id, first.Id, isStaff: false);

        Assert.Equal(ReservationStatus.Cancelled, (await t.Db.Reservations.FindAsync(r1.Id))!.Status);
        Assert.Equal(ReservationStatus.Ready, (await t.Db.Reservations.FindAsync(r2.Id))!.Status);
    }

    [Fact]
    public async Task Cancel_Throws_ForAnotherMembersReservation()
    {
        using var t = new LibraryTestHost();
        var holder = await t.AddMemberAsync();
        var owner = await t.AddMemberAsync();
        var stranger = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);
        await t.Loans.BorrowAsync(book.Id, holder.Id);
        var reservation = await t.Reservations.ReserveAsync(book.Id, owner.Id);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => t.Reservations.CancelAsync(reservation.Id, stranger.Id, isStaff: false));
    }

    [Fact]
    public async Task ExpireStale_ExpiresUnclaimedReservation_AndPromotesNext()
    {
        using var t = new LibraryTestHost();
        var holder = await t.AddMemberAsync();
        var first = await t.AddMemberAsync();
        var second = await t.AddMemberAsync();
        var book = await t.AddBookAsync(copies: 1);
        var loan = await t.Loans.BorrowAsync(book.Id, holder.Id);
        var r1 = await t.Reservations.ReserveAsync(book.Id, first.Id);
        var r2 = await t.Reservations.ReserveAsync(book.Id, second.Id);
        await t.Loans.ReturnAsync(loan.Id);

        // Simulate the hold window passing.
        var entity = await t.Db.Reservations.FindAsync(r1.Id);
        entity!.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
        await t.Db.SaveChangesAsync();

        var expired = await t.Reservations.ExpireStaleAsync();

        Assert.Equal(1, expired);
        Assert.Equal(ReservationStatus.Expired, (await t.Db.Reservations.FindAsync(r1.Id))!.Status);
        Assert.Equal(ReservationStatus.Ready, (await t.Db.Reservations.FindAsync(r2.Id))!.Status);
    }
}
