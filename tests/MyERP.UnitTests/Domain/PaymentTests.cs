using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class PaymentTests
{
    [Fact]
    public void Create_TrimsReferenceNumber()
    {
        var payment = Payment.Create(1, 50m, "  GCASH-123  ");

        Assert.Equal("GCASH-123", payment.ReferenceNumber);
        Assert.Equal(50m, payment.Amount);
        Assert.Equal(1, payment.PaymentMethodID);
    }

    [Fact]
    public void Create_BlankReferenceNumber_BecomesNull()
    {
        var payment = Payment.Create(1, 50m, "   ");

        Assert.Null(payment.ReferenceNumber);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_InvalidPaymentMethod_ThrowsValidation(int methodId)
    {
        var exception = Assert.Throws<DomainException>(() => Payment.Create(methodId, 10m, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_NonPositiveAmount_ThrowsValidation(decimal amount)
    {
        var exception = Assert.Throws<DomainException>(() => Payment.Create(1, amount, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_AmountWithMoreThanTwoDecimals_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() => Payment.Create(1, 10.123m, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(
            "Each payment must be an amount of zero or more, with at most 2 decimal places.",
            exception.Message);
    }

    [Fact]
    public void Create_ReferenceLongerThanTheLimit_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(
            () => Payment.Create(1, 10m, new string('R', Payment.ReferenceMaxLength + 1)));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Payment reference numbers can be at most 100 characters.", exception.Message);
    }

    [Fact]
    public void EnsureRequestIsValid_AllowsZeroAndBlankReference()
    {
        Payment.EnsureRequestIsValid(0m, null);
        Payment.EnsureRequestIsValid(0m, "   ");
    }
}
