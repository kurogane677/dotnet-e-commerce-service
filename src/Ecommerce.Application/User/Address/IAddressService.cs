namespace Ecommerce.Application.Addresses;
public interface IAddressService
{
    Task<IReadOnlyList<AddressResponse>> GetAsync(Guid userId, CancellationToken ct = default);
    Task<AddressResponse?> GetByIdAsync(Guid userId, Guid id, CancellationToken ct = default);
    Task<AddressResponse> CreateAsync(Guid userId, CreateAddressRequest request, CancellationToken ct = default);
    Task<AddressResponse> UpdateAsync(Guid userId, Guid id, UpdateAddressRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid id, CancellationToken ct = default);
}
