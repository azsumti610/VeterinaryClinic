using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Interfaces;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using VeterinaryClinic.Infrastructure.Identity;


namespace VeterinaryClinic.Infrastructure.Repositories
{
    public sealed class AnimalRepository : IAnimalRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        public AnimalRepository(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        public async Task<bool> DeleteOwnedAsync(
    Guid animalId,
    string ownerId,
    CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable,
                    cancellationToken);

            var owner = await _userManager.FindByIdAsync(ownerId);

            if (owner is null ||
                !owner.IsActive ||
                !await _userManager.IsInRoleAsync(owner, "Owner"))
            {
                return false;
            }

            var animal = await _context.Animals
                .FirstOrDefaultAsync(
                    animal =>
                        animal.Id == animalId &&
                        _context.AnimalOwnerships.Any(ownership =>
                            ownership.AnimalId == animal.Id &&
                            ownership.OwnerId == ownerId &&
                            ownership.IsActive &&
                            ownership.IsPrimary),
                    cancellationToken);

            if (animal is null)
            {
                return false;
            }

            // Проверка за съществуващи часове
            var hasAppointments = await _context.Appointments
                .AnyAsync(x => x.AnimalId == animalId, cancellationToken);

            // Проверка за медицинска история
            var hasVisits = await _context.Visits
                .AnyAsync(x => x.AnimalId == animalId, cancellationToken);

            if (hasAppointments || hasVisits)
            {
                throw new InvalidOperationException(
                    "Животното не може да бъде изтрито, защото има записани часове или медицинска история.");
            }

            // Изтриване на свързаните записи за собственост
            var ownerships = await _context.AnimalOwnerships
                .Where(x => x.AnimalId == animalId)
                .ToListAsync(cancellationToken);

            // Изтриване на заявките за съсобственост
            var coOwnershipRequests = await _context.CoOwnershipRequests
                .Where(x => x.AnimalId == animalId)
                .ToListAsync(cancellationToken);

            // Изтриване на историята на смяната на собствеността
            var primaryOwnerChanges = await _context.PrimaryOwnerChanges
                .Where(x => x.AnimalId == animalId)
                .ToListAsync(cancellationToken);

            _context.AnimalOwnerships.RemoveRange(ownerships);

            _context.CoOwnershipRequests.RemoveRange(coOwnershipRequests);

            _context.PrimaryOwnerChanges.RemoveRange(primaryOwnerChanges);

            // Истинско изтриване на животното
            _context.Animals.Remove(animal);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        public async Task AddWithOwnerAsync(
            Animal animal,
            AnimalOwnership ownership,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(animal);
            ArgumentNullException.ThrowIfNull(ownership);
            if (ownership.AnimalId != animal.Id ||
                !ownership.IsActive ||
                !ownership.IsPrimary ||
                ownership.OwnerId != ownership.ConfirmedByUserId)
            {
                throw new InvalidOperationException(
                    "Невалидна първоначална собственост на животното.");
            }
            var owner = await _userManager.FindByIdAsync(
                ownership.OwnerId);
            if (owner is null ||
                !owner.IsActive ||
                !await _userManager.IsInRoleAsync(owner, "Owner"))
            {
                throw new InvalidOperationException(
                    "Само активен собственик може да добавя свое животно.");
            }
            _context.Animals.Add(animal);
            _context.AnimalOwnerships.Add(ownership);
            await _context.SaveChangesAsync(cancellationToken);
        }
        public async Task<bool> UpdateOwnedAsync(
    Guid animalId,
    string ownerId,
    string name,
    string species,
    string? breed,
    DateTime? dateOfBirth,
    AnimalSex sex,
    string? distinguishingMarks,
    string? healthNotes,
    CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable,
                    cancellationToken);

            var owner = await _userManager.FindByIdAsync(ownerId);

            if (owner is null ||
                !owner.IsActive ||
                !await _userManager.IsInRoleAsync(owner, "Owner"))
            {
                return false;
            }

            var animal = await _context.Animals
                .FirstOrDefaultAsync(
                    animal =>
                        animal.Id == animalId &&
                        _context.AnimalOwnerships.Any(ownership =>
                            ownership.AnimalId == animal.Id &&
                            ownership.OwnerId == ownerId &&
                            ownership.IsActive),
                    cancellationToken);

            if (animal is null)
            {
                return false;
            }

            animal.UpdateDetails(
                name,
                species,
                breed,
                dateOfBirth,
                sex,
                distinguishingMarks,
                healthNotes);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        public async Task<IReadOnlyList<Animal>> GetOwnedAsync(
            string ownerId,
            string? search = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
            var query = _context.Animals
                .AsNoTracking()
                .Where(animal =>
                    _context.AnimalOwnerships.Any(ownership =>
                        ownership.AnimalId == animal.Id &&
                        ownership.OwnerId == ownerId &&
                        ownership.IsActive));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(animal =>
                    animal.Name.Contains(term) ||
                    animal.Species.Contains(term) ||
                    (animal.Breed != null &&
                     animal.Breed.Contains(term)));
            }
            return await query
                .OrderBy(animal => animal.Name)
                .ThenBy(animal => animal.Id)
                .ToListAsync(cancellationToken);
        }
        public async Task<Animal?> GetOwnedByIdAsync(
            Guid animalId,
            string ownerId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
            return await _context.Animals
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    animal =>
                        animal.Id == animalId &&
                        _context.AnimalOwnerships.Any(ownership =>
                            ownership.AnimalId == animal.Id &&
                            ownership.OwnerId == ownerId &&
                            ownership.IsActive),
                    cancellationToken);
        }
    }
}
