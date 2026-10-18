using System.ComponentModel.DataAnnotations;
namespace Ecommerce.Application.Addresses;
public sealed record AddressResponse(Guid Id, string? Label, string Line1, string? Line2, string City, string? State, string? PostalCode, string Country, bool IsDefault);
public sealed record CreateAddressRequest(string? Label, [Required, MaxLength(255)] string Line1, string? Line2, [Required, MaxLength(100)] string City, string? State, string? PostalCode, [Required, MaxLength(100)] string Country, bool IsDefault);
public sealed record UpdateAddressRequest(string? Label, [Required, MaxLength(255)] string Line1, string? Line2, [Required, MaxLength(100)] string City, string? State, string? PostalCode, [Required, MaxLength(100)] string Country, bool IsDefault);
