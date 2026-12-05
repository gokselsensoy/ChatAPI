using Domain.Enums;
using Domain.Events.BranchEvents;
using Domain.Exceptions;
using Domain.SeedWork;
using Domain.ValueObjects;

namespace Domain.Entities
{
    public class Branch : Entity, IAggregateRoot
    {
        public string Name { get; private set; }
        public Address Address { get; private set; }
        public string? FileId { get; private set; }
        public BranchType BranchType { get; private set; }
        public Guid BrandId { get; private set; }

        private readonly List<BranchTag> _tags = new(); // <--- DİKKAT: BranchTag olmalı
        public IReadOnlyCollection<BranchTag> Tags => _tags.AsReadOnly();

        // Navigations
        public Brand? Brand { get; private set; }
        public ICollection<ChatRoom> ChatRooms { get; private set; } = new List<ChatRoom>();
        public ICollection<Blacklist> Blacklists { get; private set; } = new List<Blacklist>();
        public ICollection<Menu> Menus { get; private set; } = new List<Menu>();
        public ICollection<Announcement> Announcements { get; private set; } = new List<Announcement>();
        public ICollection<BranchAdminMap> BranchAdminMaps { get; private set; } = new List<BranchAdminMap>();

        private Branch() { }

        public static Branch Create(
            string name,
            Guid brandId,
            Address address, // Adres VO'su dışarıda oluşturulup buraya verilir
            BranchType branchType,
            string? fileId = null,
            IEnumerable<BranchTag>? tags = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new BranchDomainException("Şube adı (Name) boş olamaz.");

            if (brandId == Guid.Empty)
                throw new BranchDomainException("Şube bir Markaya (BrandId) bağlı olmalıdır.");

            if (address == null)
                throw new BranchDomainException("Adres bilgisi (Address) boş olamaz.");

            // Lat/Long zorunluluğunu VO içinde veya burada kontrol edebilirsiniz
            if (address.Location == null || address.Location.IsEmpty)
                throw new BranchDomainException("Konum bilgisi (Location) girilmelidir.");

            var branch = new Branch
            {
                Id = Guid.NewGuid(),
                Name = name,
                BrandId = brandId,
                Address = address,
                BranchType = branchType,
                FileId = fileId
            };

            if (tags != null && tags.Any())
            {
                branch._tags.AddRange(tags.Distinct());
            }

            branch.AddDomainEvent(new BranchCreatedDomainEvent(branch.Id, branch.BrandId, branch.Name));

            return branch;
        }

        public void Update(
            string name,
            Guid brandId,
            Address address,
            BranchType branchType,
            string? fileId,
            IEnumerable<BranchTag>? tags = null)
        {
            // Validationlar
            if (string.IsNullOrWhiteSpace(name))
                throw new BranchDomainException("Şube adı (Name) boş olamaz.");

            if (address == null)
                throw new BranchDomainException("Adres bilgisi (Address) boş olamaz.");

            if (address.Location == null || address.Location.IsEmpty)
                throw new BranchDomainException("Konum bilgisi (Location) boş olamaz.");

            if (brandId == Guid.Empty)
                throw new BranchDomainException("Marka (BrandId) boş olamaz.");

            Name = name;
            BrandId = brandId;
            Address = address;
            BranchType = branchType;
            FileId = fileId;

            _tags.Clear();
            if (tags != null && tags.Any())
            {
                _tags.AddRange(tags.Distinct());
            }

            // Event fırlat
            AddDomainEvent(new BranchUpdatedDomainEvent(Id, BrandId, Name));
        }

        // --- İş Metotları (Business Logic) ---

        public void ChangeAddress(Address newAddress)
        {
            if (newAddress == null)
                throw new BranchDomainException("Yeni adres boş olamaz.");

            if (Address == newAddress)
                return;

            Address = newAddress;

            AddDomainEvent(new BranchUpdatedDomainEvent(Id, BrandId, Name));
        }

        public void UpdateDetails(string newName, BranchType newType, string? newFileId)
        {
            if (string.IsNullOrWhiteSpace(newName))
                throw new BranchDomainException("Şube adı boş olamaz.");

            Name = newName;
            BranchType = newType;
            FileId = newFileId;

            // Detaylar değiştiğinde de event fırlatılabilir
            AddDomainEvent(new BranchUpdatedDomainEvent(Id, BrandId, Name));
        }

        /// <summary>
        /// Marka sahibi dışındaki kullanıcıları şube yöneticisi olarak atamak için (BranchAdminMap).
        /// </summary>
        public void AssignDelegatedAdmin(Guid userId)
        {
            if (userId == Guid.Empty)
                throw new BranchDomainException("Kullanıcı Id geçersiz.");

            if (BranchAdminMaps.Any(m => m.UserId == userId))
                throw new BranchDomainException("Bu kullanıcı zaten bu şube için atanmış yönetici.");

            BranchAdminMaps.Add(BranchAdminMap.Create(Id, userId, BranchStaffRole.Manager));
        }

        /// <summary>
        /// BranchAdminMap üzerinden atanmış yöneticiliği kaldırır. Marka sahibi için map kaydı yoksa işlem uygulanamaz.
        /// </summary>
        public void RemoveDelegatedAdmin(Guid userId)
        {
            if (userId == Guid.Empty)
                throw new BranchDomainException("Kullanıcı Id geçersiz.");

            var map = BranchAdminMaps.FirstOrDefault(m => m.UserId == userId);
            if (map == null)
                throw new BranchDomainException("Bu kullanıcı bu şubenin atanmış yöneticileri arasında değil.");

            BranchAdminMaps.Remove(map);
        }

        /// <summary>
        /// Kullanıcının şubedeki kadro rolünü (Müdür veya Çalışan) atar ya da günceller.
        /// </summary>
        public void SetStaffRole(Guid userId, BranchStaffRole role)
        {
            if (userId == Guid.Empty)
                throw new BranchDomainException("Kullanıcı Id geçersiz.");

            if (!Enum.IsDefined(role))
                throw new BranchDomainException("Geçersiz şube rolü.");

            var existing = BranchAdminMaps.FirstOrDefault(m => m.UserId == userId);
            if (existing != null)
            {
                existing.UpdateRole(role);
                return;
            }

            BranchAdminMaps.Add(BranchAdminMap.Create(Id, userId, role));
        }

        /// <summary>
        /// Kullanıcının şubedeki kadro kaydını kaldırarak standart müşteri rolüne döndürür.
        /// </summary>
        public void ClearStaffRole(Guid userId)
        {
            if (userId == Guid.Empty)
                throw new BranchDomainException("Kullanıcı Id geçersiz.");

            var existing = BranchAdminMaps.FirstOrDefault(m => m.UserId == userId);
            if (existing != null)
            {
                BranchAdminMaps.Remove(existing);
            }
        }
    }
}
