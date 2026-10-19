using Ecommerce.Application.Repositories;
using AddressEntity = Ecommerce.Domain.Entities.User.Addresses;
namespace Ecommerce.Application.Addresses;
internal sealed class AddressService(IAddressRepository repository, IUnitOfWork unitOfWork) : IAddressService
{
    public async Task<IReadOnlyList<AddressResponse>> GetAsync(Guid userId, CancellationToken ct = default) => (await repository.GetAsync(userId, ct)).Select(Map).ToList();
    public async Task<AddressResponse?> GetByIdAsync(Guid userId, Guid id, CancellationToken ct = default) => (await repository.FindAsync(userId, id, ct)) is { } address ? Map(address) : null;
    public async Task<AddressResponse> CreateAsync(Guid userId, CreateAddressRequest request, CancellationToken ct = default)
    {
        Validate(request.Line1, request.City, request.Country); if (request.IsDefault) await ClearDefaultsAsync(userId, ct); var address = new AddressEntity { UserId = userId, Label = request.Label?.Trim(), Line1 = request.Line1.Trim(), Line2 = request.Line2?.Trim(), City = request.City.Trim(), State = request.State?.Trim(), PostalCode = request.PostalCode?.Trim(), Country = request.Country.Trim(), IsDefault = request.IsDefault }; await repository.AddAsync(address, ct); await unitOfWork.SaveChangesAsync(ct); return Map(address);
    }
    public async Task<AddressResponse> UpdateAsync(Guid userId, Guid id, UpdateAddressRequest request, CancellationToken ct = default)
    {
        Validate(request.Line1, request.City, request.Country); var address = await repository.FindAsync(userId, id, ct) ?? throw new KeyNotFoundException("Address not found"); if (request.IsDefault) await ClearDefaultsAsync(userId, ct); address.Label = request.Label?.Trim(); address.Line1 = request.Line1.Trim(); address.Line2 = request.Line2?.Trim(); address.City = request.City.Trim(); address.State = request.State?.Trim(); address.PostalCode = request.PostalCode?.Trim(); address.Country = request.Country.Trim(); address.IsDefault = request.IsDefault; address.UpdatedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct); return Map(address);
    }
    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken ct = default) { var address = await repository.FindAsync(userId, id, ct) ?? throw new KeyNotFoundException("Address not found"); repository.Delete(address); await unitOfWork.SaveChangesAsync(ct); }
    private async Task ClearDefaultsAsync(Guid userId, CancellationToken ct) { foreach (var address in await repository.GetAsync(userId, ct)) address.IsDefault = false; }
    private static void Validate(string line1, string city, string country) { if (string.IsNullOrWhiteSpace(line1) || string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(country)) throw new ArgumentException("Line1, city, and country are required"); }
    private static AddressResponse Map(AddressEntity x) => new(x.Id, x.Label, x.Line1, x.Line2, x.City, x.State, x.PostalCode, x.Country, x.IsDefault);
}
