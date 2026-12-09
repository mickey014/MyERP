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
}
