using AssetFlow.Domain.Common;
using AssetFlow.Domain.Lending;

namespace AssetFlow.Domain.Tests.Lending;

public class LoanTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Start_accepts_a_due_date_equal_to_the_checkout_time()
    {
        var loan = StartLoan(dueAt: Now);

        Assert.True(loan.IsOpen);
        Assert.Equal(Now, loan.DueAt);
    }

    [Fact]
    public void Start_rejects_a_due_date_before_the_checkout()
    {
        var exception = Assert.Throws<InvalidValueException>(() => StartLoan(dueAt: Now.AddDays(-1)));

        Assert.Equal("dueAt", exception.Field);
        Assert.Equal("VALIDATION_ERROR", exception.Code);
    }

    [Fact]
    public void Start_accepts_a_loan_without_due_date()
    {
        var loan = StartLoan(dueAt: null);

        Assert.Null(loan.DueAt);
        Assert.False(loan.IsOverdueAt(Now.AddYears(5)));
    }

    [Fact]
    public void Loan_is_overdue_only_after_its_due_date_while_open()
    {
        var loan = StartLoan(dueAt: Now.AddDays(1));

        Assert.False(loan.IsOverdueAt(Now));
        Assert.False(loan.IsOverdueAt(Now.AddDays(1)));
        Assert.True(loan.IsOverdueAt(Now.AddDays(1).AddSeconds(1)));
    }

    [Fact]
    public void Returned_loan_is_never_overdue()
    {
        var loan = StartLoan(dueAt: Now.AddDays(1));
        loan.Return(Guid.NewGuid(), Now.AddDays(2));

        Assert.False(loan.IsOverdueAt(Now.AddDays(10)));
        Assert.Equal(LoanStatus.Returned, loan.StatusAt(Now.AddDays(10)));
    }

    [Theory]
    [InlineData(0, LoanStatus.Active)]
    [InlineData(2, LoanStatus.Overdue)]
    public void Status_reflects_due_date_while_open(int daysAfterStart, LoanStatus expected)
    {
        var loan = StartLoan(dueAt: Now.AddDays(1));

        Assert.Equal(expected, loan.StatusAt(Now.AddDays(daysAfterStart)));
    }

    [Fact]
    public void Return_closes_the_loan_and_keeps_its_history()
    {
        var loan = StartLoan(dueAt: Now.AddDays(5));
        var returnedBy = Guid.NewGuid();

        loan.Return(returnedBy, Now.AddHours(3));

        Assert.False(loan.IsOpen);
        Assert.Equal(returnedBy, loan.ReturnedById);
        Assert.Equal(Now.AddHours(3), loan.ReturnedAt);
        Assert.Equal(Now, loan.CheckedOutAt);
    }

    [Fact]
    public void Returning_twice_is_a_business_rule_violation()
    {
        var loan = StartLoan(dueAt: null);
        loan.Return(Guid.NewGuid(), Now.AddHours(1));

        var exception = Assert.Throws<BusinessRuleViolationException>(() => loan.Return(Guid.NewGuid(), Now.AddHours(2)));

        Assert.Equal("LOAN_ALREADY_RETURNED", exception.Code);
    }

    private static Loan StartLoan(DateTimeOffset? dueAt) =>
        Loan.Start(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), dueAt, Now);
}
