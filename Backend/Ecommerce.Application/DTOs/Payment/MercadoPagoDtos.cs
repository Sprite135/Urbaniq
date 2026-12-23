using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Application.DTOs.Payment;

public sealed class MercadoPagoCheckoutResponseDto
{
    public string PreferenceId { get; set; } = string.Empty;
    public string CheckoutUrl { get; set; } = string.Empty;
}

public sealed class VerifyMercadoPagoRequestDto
{
    public Guid OrderId { get; set; }

    [Required, RegularExpression(@"^(?:\d{1,30}|ORD[A-Z0-9]{1,45})$")]
    public string PaymentId { get; set; } = string.Empty;
}

public sealed class MercadoPagoPaymentDto
{
    public string PaymentId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ExternalReference { get; set; } = string.Empty;
    public decimal TransactionAmount { get; set; }
    public string CurrencyId { get; set; } = string.Empty;
}

public sealed class MercadoPagoYapeRequestDto
{
    [Required]
    public Guid OrderId { get; set; }

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{9}$")]
    public string PhoneNumber { get; set; } = string.Empty;
}

public sealed class MercadoPagoCardRequestDto
{
    public Guid OrderId { get; set; }

    public decimal ExpectedAmount { get; set; }

    [Required, StringLength(256)]
    public string Token { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[a-zA-Z0-9_]{1,40}$")]
    public string PaymentMethodId { get; set; } = string.Empty;

    [Range(1, 48)]
    public int Installments { get; set; }

    [Required, RegularExpression(@"^(credit_card|debit_card)$")]
    public string PaymentType { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^[a-zA-Z.]{1,10}$")]
    public string? IdentificationType { get; set; }

    [RegularExpression(@"^[a-zA-Z0-9-]{1,25}$")]
    public string? IdentificationNumber { get; set; }
}

public sealed class MercadoPagoYapeResponseDto
{
    public string PaymentId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsSuccessful { get; set; }
}
