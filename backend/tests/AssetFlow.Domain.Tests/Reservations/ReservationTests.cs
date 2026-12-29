using AssetFlow.Domain.Common;
using AssetFlow.Domain.Reservations;

namespace AssetFlow.Domain.Tests.Reservations;

public class ReservationTests
{
    private static readonly DateOnly Today = new(2026, 10, 28);
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_period_cannot_start_in_the_past()  // RES-01
    {
        var exception = Assert.Throws<InvalidValueException>(() =>
            ReservationPeriod.Create(Today.AddDays(-1), Today.AddDays(2), Today));

        Assert.Equal("startsOn", exception.Field);
    }

    [Fact]
    public void A_period_cannot_end_before_it_starts()
    {
        var exception = Assert.Throws<InvalidValueException>(() =>
            ReservationPeriod.Create(Today.AddDays(5), Today.AddDays(4), Today));

        Assert.Equal("endsOn", exception.Field);
    }

    [Fact]
    public void A_period_of_at_most_365_days_is_accepted_and_longer_is_refused()
    {
        var accepted = ReservationPeriod.Create(Today, Today.AddDays(ReservationPeriod.MaxDurationDays), Today);

        Assert.Equal(Today.AddDays(ReservationPeriod.MaxDurationDays), accepted.EndsOn);
        Assert.Throws<InvalidValueException>(() => ReservationPeriod.Create(Today, Today.AddDays(ReservationPeriod.MaxDurationDays + 1), Today));
    }

    [Fact]
    public void Status_follows_cancellation_fulfilment_and_the_end_date()
    {
        var reservation = NewReservation(Today.AddDays(1), Today.AddDays(3));

        Assert.Equal(ReservationStatus.Active, reservation.StatusAt(Today));
        Assert.Equal(ReservationStatus.Expired, reservation.StatusAt(Today.AddDays(4)));
    }

    [Fact]
    public void Cancelling_twice_is_refused_and_keeps_the_cancellation_date()  // RES-04
    {
        var reservation = NewReservation(Today.AddDays(1), Today.AddDays(3));
        reservation.Cancel(Now, Today);

        var exception = Assert.Throws<BusinessRuleViolationException>(() => reservation.Cancel(Now.AddHours(1), Today));

        Assert.Equal("RESERVATION_NOT_ACTIVE", exception.Code);
        Assert.Equal(ReservationStatus.Cancelled, reservation.StatusAt(Today));
        Assert.Equal(Now, reservation.CancelledAt);
    }

    [Fact]
    public void An_expired_reservation_cannot_be_fulfilled()
    {
        var reservation = NewReservation(Today.AddDays(1), Today.AddDays(3));

        var exception = Assert.Throws<BusinessRuleViolationException>(() => reservation.Fulfill(Guid.NewGuid(), Today.AddDays(4)));

        Assert.Equal("RESERVATION_NOT_ACTIVE", exception.Code);
    }

    [Fact]
    public void Fulfilling_records_the_loan_and_keeps_the_period()
    {
        var reservation = NewReservation(Today.AddDays(1), Today.AddDays(3));
        var loanId = Guid.NewGuid();

        reservation.Fulfill(loanId, Today);

        Assert.Equal(loanId, reservation.FulfilledByLoanId);
        Assert.Equal(ReservationStatus.Fulfilled, reservation.StatusAt(Today));
        Assert.Equal(Today.AddDays(3), reservation.EndsOn);
    }

    [Fact]
    public void Periods_overlap_on_inclusive_bounds()
    {
        var reservation = NewReservation(Today.AddDays(5), Today.AddDays(9));

        Assert.True(reservation.OverlapsWith(Today.AddDays(9), Today.AddDays(12)));
        Assert.False(reservation.OverlapsWith(Today.AddDays(10), Today.AddDays(12)));
        Assert.False(reservation.OverlapsWith(Today, Today.AddDays(4)));
    }

    [Fact]
    public void Overlapping_active_reservations_are_refused()  // RES-02
    {
        var existing = new[] { NewReservation(Today.AddDays(5), Today.AddDays(9)) };
        var period = ReservationPeriod.Create(Today.AddDays(9), Today.AddDays(11), Today);

        var exception = Assert.Throws<BusinessRuleViolationException>(() => ReservationPolicy.EnsureNoOverlap(existing, Today, period));

        Assert.Equal("RESERVATION_CONFLICT", exception.Code);
    }

    [Fact]
    public void Fulfilled_or_cancelled_reservations_do_not_block_a_new_period()
    {
        var fulfilled = NewReservation(Today.AddDays(5), Today.AddDays(9));
        fulfilled.Fulfill(Guid.NewGuid(), Today);
        var cancelled = NewReservation(Today.AddDays(5), Today.AddDays(9));
        cancelled.Cancel(Now, Today);
        var period = ReservationPeriod.Create(Today.AddDays(6), Today.AddDays(8), Today);

        ReservationPolicy.EnsureNoOverlap([fulfilled, cancelled], Today, period);
    }

    [Fact]
    public void An_asset_with_an_active_reservation_cannot_be_archived()
    {
        var reservation = NewReservation(Today.AddDays(5), Today.AddDays(9));

        var exception = Assert.Throws<BusinessRuleViolationException>(() =>
            ReservationPolicy.EnsureAssetCanBeArchived([reservation], Today));

        Assert.Equal("ASSET_HAS_RESERVATIONS", exception.Code);
    }

    [Fact]
    public void A_loan_is_blocked_only_by_active_reservations_it_overlaps()  // RES-05
    {
        var reservation = NewReservation(Today.AddDays(5), Today.AddDays(9));

        ReservationPolicy.EnsureLoanDoesNotConflict([reservation], Today, Today, Today.AddDays(4));
        Assert.Throws<BusinessRuleViolationException>(() =>
            ReservationPolicy.EnsureLoanDoesNotConflict([reservation], Today, Today, Today.AddDays(5)));
    }

    private static Reservation NewReservation(DateOnly startsOn, DateOnly endsOn) => Reservation.Create(
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        ReservationPeriod.Create(startsOn, endsOn, Today),
        Now);
}
