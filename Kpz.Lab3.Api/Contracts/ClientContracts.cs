using System.ComponentModel.DataAnnotations;

namespace Kpz.Lab3.Api.Contracts;

/// <summary>Рядок списку клієнтів.</summary>
public sealed record ClientListItemDto(int Id, string FullName, string Phone, string? Email, int AddressCount, int RequestCount);

/// <summary>Клієнт з адресами.</summary>
public sealed record ClientDto(int Id, string FullName, string Phone, string? Email, IReadOnlyList<AddressDto> Addresses);

public sealed record AddressDto(int Id, string City, string Street, string Building, string? Apartment);

/// <summary>Дані для створення клієнта. Адреси додаються окремим запитом.</summary>
public sealed record CreateClientDto(
    [Required(ErrorMessage = "ПІБ є обов'язковим.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "ПІБ має містити від 2 до 150 символів.")]
    string FullName,
    [Required(ErrorMessage = "Телефон є обов'язковим.")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")]
    string Phone,
    [EmailAddress(ErrorMessage = "Некоректна адреса e-mail.")]
    [StringLength(256)]
    string? Email);

/// <summary>Повна заміна даних клієнта (PUT).</summary>
public sealed record UpdateClientDto(
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    [Required, RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")] string Phone,
    [EmailAddress, StringLength(256)] string? Email);

public sealed record CreateAddressDto(
    [Required, StringLength(100, MinimumLength = 2)] string City,
    [Required, StringLength(150, MinimumLength = 2)] string Street,
    [Required, StringLength(20)] string Building,
    [StringLength(20)] string? Apartment);

public sealed class ClientQuery : PageQuery
{
    /// <summary>Пошук за частиною ПІБ або телефону.</summary>
    [StringLength(100)]
    public string? Search { get; set; }

    protected override IReadOnlyCollection<string> SortFields { get; } = ["id", "fullName", "phone"];
}
