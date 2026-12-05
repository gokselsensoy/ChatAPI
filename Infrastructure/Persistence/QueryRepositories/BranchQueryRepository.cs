using Application.Abstractions.QueryRepositories;
using Application.Features.Branchs.DTOs;
using Application.Shared.Pagination;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Domain;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class BranchQueryRepository : IBranchQueryRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public BranchQueryRepository(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<BranchDto?> GetByIdAsync(Guid branchId, CancellationToken cancellationToken = default)
        {
            // 1. Veriyi Entity olarak çekiyoruz
            var branch = await _context.Branches
                .AsNoTracking()
                .Where(b => b.Id == branchId)
                .FirstOrDefaultAsync(cancellationToken);

            // 2. Eğer null geldiyse null dön
            if (branch == null) return null;

            // 3. Hafızada AutoMapper ile DTO'ya dönüştür
            return _mapper.Map<BranchDto>(branch);
        }

        public async Task<PaginatedResponse<BranchDto>> GetBranchesByBrandIdAsync(
            Guid brandId,
            PaginatedRequest pagination,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            // 1. Query'yi Branch Entity'si üzerinden kuruyoruz (ProjectTo SİLİNDİ)
            var query = _context.Branches
                .AsNoTracking()
                .Where(b => b.BrandId == brandId && !b.IsDeleted);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var pattern = $"%{searchTerm.Trim()}%";
                query = query.Where(b =>
                    EF.Functions.ILike(b.Name, pattern) ||
                    EF.Functions.ILike(b.Address.City, pattern) ||
                    EF.Functions.ILike(b.Address.District, pattern) ||
                    EF.Functions.ILike(b.Address.Street, pattern));
            }

            query = query.OrderBy(b => b.Name);

            // 2. Sayfalama ve Count işlemleri (Veritabanında yapılıyor)
            var count = await query.CountAsync(cancellationToken);

            // 3. Veriyi Branch listesi olarak çekiyoruz
            var branches = await query
                .Skip((pagination.PageNumber - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToListAsync(cancellationToken);

            // 4. Çekilen listeyi RAM'de DTO listesine çeviriyoruz
            var items = _mapper.Map<List<BranchDto>>(branches);

            return new PaginatedResponse<BranchDto>(items, count, pagination.PageNumber, pagination.PageSize);
        }

        public async Task<NearbyBranchesResponse> GetNearbyBranchesAsync(
    decimal latitude,
    decimal longitude,
    int distanceInMeters,
    Guid? currentUserId,
    IReadOnlyList<BranchTag>? tags,
    PaginatedRequest pagination,
    BranchType? branchType = null,
    bool onlyCheckInAvailable = false,
    CancellationToken cancellationToken = default)
        {
            // 1. Konum nesnesini oluştur
            var userLocation = new Point((double)longitude, (double)latitude) { SRID = 4326 };

            var skipGeoFilter = false;
            if (currentUserId.HasValue && !onlyCheckInAvailable)
            {
                var userId = currentUserId.Value;
                // Brand owner veya herhangi bir şubede atanmış müdür ise mesafe filtresi bypass edilir.
                skipGeoFilter = await _context.Brands.AsNoTracking().AnyAsync(b => b.OwnerUserId == userId && !b.IsDeleted, cancellationToken)
                    || await _context.BranchAdminMaps.AsNoTracking().AnyAsync(m => m.UserId == userId && !m.IsDeleted && m.Role == BranchStaffRole.Manager, cancellationToken);
            }

            // 2. Temel Sorgu (Veritabanında filtreleme)
            var query = _context.Branches.AsNoTracking().AsQueryable();
            var checkInRadiusInDegrees = GeoConstants.CheckInRadiusInMeters / GeoConstants.DegreesToMetersFactor;

            if (onlyCheckInAvailable)
            {
                query = query.Where(b => b.Address.Location.Distance(userLocation) <= checkInRadiusInDegrees);
            }
            else if (!skipGeoFilter)
            {
                query = query.Where(b => EF.Functions.IsWithinDistance(
                                    b.Address.Location,
                                    userLocation,
                                    distanceInMeters,
                                    true));
            }

            if (branchType.HasValue)
            {
                query = query.Where(b => b.BranchType == branchType.Value);
            }

            query = ApplyTagFilter(query, tags);

            // 3. Mesafeye göre sırala
            query = query.OrderBy(b => b.Address.Location.Distance(userLocation));

            // 4. Toplam Kayıt Sayısı ve Check-In Yapılabilir Şube Sayısı
            var totalCount = await query.CountAsync(cancellationToken);

            var checkInQuery = ApplyTagFilter(_context.Branches.AsNoTracking(), tags);
            if (branchType.HasValue)
            {
                checkInQuery = checkInQuery.Where(b => b.BranchType == branchType.Value);
            }
            var checkInAvailableCount = await checkInQuery
                .CountAsync(
                    b => b.Address.Location.Distance(userLocation) <= checkInRadiusInDegrees,
                    cancellationToken);

            // 5. Veriyi Entity Olarak Çek (Çeviri Hatasını Önlemek İçin)
            var branches = await query
                .Skip((pagination.PageNumber - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToListAsync(cancellationToken);

            // 6. RAM'de DTO'ya Çevir 
            // (Tags, Country, Latitude vb. her şey burada otomatik eşleşir)
            var items = _mapper.Map<List<NearbyBranchDto>>(branches);

            // 7. Sayfadaki şubelerin yoğunluk verileri (tek seferde, N+1 olmadan)
            var branchIds = items.Select(i => i.Id).ToList();
            var now = DateTime.UtcNow;
            var activeCounts = await GetActiveUserCountsAsync(branchIds, now, cancellationToken);
            var baselines = await GetHistoricalBaselinesAsync(branchIds, now, cancellationToken);

            // 8. AutoMapper'da Ignore Ettiğimiz Dinamik Alanları Doldur
            foreach (var item in items)
            {
                // A. Mesafe Hesaplama
                // (PostGIS'ten gelen SRID: 4326 derece cinsinden döner, metreye çevirmek için ~111195 ile çarpıyoruz)
                var branchLocation = new Point((double)item.Longitude, (double)item.Latitude) { SRID = 4326 };
                item.DistanceInMeters = GeoConstants.DistanceInMeters(branchLocation, userLocation);
                item.CanCheckIn = item.DistanceInMeters <= GeoConstants.CheckInRadiusInMeters;

                // B. Yoğunluk (aktif check-in sayısı, şubenin kendi geçmiş ortalamasına göre)
                var activeCount = activeCounts.GetValueOrDefault(item.Id);
                var baseline = baselines.GetValueOrDefault(item.Id);
                item.FullnessLevel = BranchOccupancy.CalculateLevel(activeCount, baseline);
                item.FullnessLabel = BranchOccupancy.GetLabel(item.FullnessLevel);
            }

            return new NearbyBranchesResponse(
                items,
                totalCount,
                pagination.PageNumber,
                pagination.PageSize,
                checkInAvailableCount,
                GeoConstants.CheckInRadiusInMeters);
        }

        /// <summary>
        /// Şu an şubede check-in'li olan (ve check-in'i çok eski olmayan) kullanıcı sayıları.
        /// </summary>
        private async Task<Dictionary<Guid, int>> GetActiveUserCountsAsync(
            List<Guid> branchIds,
            DateTime now,
            CancellationToken cancellationToken)
        {
            if (branchIds.Count == 0)
                return new Dictionary<Guid, int>();

            var activeSince = now - BranchOccupancy.ActiveCheckInWindow;

            return await _context.UserLocations
                .AsNoTracking()
                .Where(ul => branchIds.Contains(ul.BranchId) && ul.CheckInTime >= activeSince)
                .GroupBy(ul => ul.BranchId)
                .Select(g => new { BranchId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.BranchId, x => x.Count, cancellationToken);
        }

        /// <summary>
        /// Son N haftada aynı gün ve saatte şubede bulunan ortalama kullanıcı sayısı.
        /// </summary>
        private async Task<Dictionary<Guid, double>> GetHistoricalBaselinesAsync(
            List<Guid> branchIds,
            DateTime now,
            CancellationToken cancellationToken)
        {
            var totals = new Dictionary<Guid, int>();
            if (branchIds.Count == 0)
                return new Dictionary<Guid, double>();

            var window = BranchOccupancy.ActiveCheckInWindow;

            for (var week = 1; week <= BranchOccupancy.HistoryWeeks; week++)
            {
                var sampleTime = now.AddDays(-7 * week);
                var windowStart = sampleTime - window;

                // sampleTime anında şubede olan kullanıcılar:
                // o andan önce (ama pencere içinde) giriş yapmış ve o anda henüz çıkmamış.
                var counts = await _context.CheckInHistories
                    .AsNoTracking()
                    .Where(h => branchIds.Contains(h.BranchId)
                        && h.CheckInTime <= sampleTime
                        && h.CheckInTime > windowStart
                        && (h.CheckOutTime == null || h.CheckOutTime > sampleTime))
                    .GroupBy(h => h.BranchId)
                    .Select(g => new { BranchId = g.Key, Count = g.Select(h => h.UserId).Distinct().Count() })
                    .ToListAsync(cancellationToken);

                foreach (var c in counts)
                    totals[c.BranchId] = totals.GetValueOrDefault(c.BranchId) + c.Count;
            }

            return totals.ToDictionary(
                x => x.Key,
                x => (double)x.Value / BranchOccupancy.HistoryWeeks);
        }



        public async Task<bool> CanUserManageBranchAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default)
        {
            return await _context.Branches
                .AsNoTracking()
                .Where(b => b.Id == branchId && !b.IsDeleted)
                .AnyAsync(b => b.Brand!.OwnerUserId == userId
                    || _context.BranchAdminMaps.Any(m => m.BranchId == branchId
                        && m.UserId == userId
                        && !m.IsDeleted
                        && m.Role == BranchStaffRole.Manager),
                    cancellationToken);
        }

        public async Task<BranchUserRole> GetUserBranchRoleAsync(Guid branchId, Guid userId, CancellationToken cancellationToken = default)
        {
            var ownerUserId = await GetBrandOwnerUserIdForBranchAsync(branchId, cancellationToken);
            if (ownerUserId.HasValue && ownerUserId.Value == userId)
                return BranchUserRole.BrandOwner;

            var staffRole = await _context.BranchAdminMaps
                .AsNoTracking()
                .Where(m => m.BranchId == branchId && m.UserId == userId && !m.IsDeleted)
                .Select(m => (BranchStaffRole?)m.Role)
                .FirstOrDefaultAsync(cancellationToken);

            return staffRole switch
            {
                BranchStaffRole.Manager => BranchUserRole.Manager,
                BranchStaffRole.Staff => BranchUserRole.Staff,
                _ => BranchUserRole.Customer
            };
        }

        public async Task<HashSet<Guid>> GetBranchPrivilegedUserIdsAsync(Guid branchId, CancellationToken cancellationToken = default)
        {
            var ownerUserId = await _context.Branches
                .AsNoTracking()
                .Where(b => b.Id == branchId && !b.IsDeleted)
                .Select(b => (Guid?)b.Brand!.OwnerUserId)
                .FirstOrDefaultAsync(cancellationToken);

            var mapped = await _context.BranchAdminMaps
                .AsNoTracking()
                .Where(m => m.BranchId == branchId && !m.IsDeleted && m.Role == BranchStaffRole.Manager)
                .Select(m => m.UserId)
                .ToListAsync(cancellationToken);

            var set = new HashSet<Guid>(mapped);
            if (ownerUserId.HasValue)
                set.Add(ownerUserId.Value);

            return set;
        }

        public async Task<Guid?> GetBrandOwnerUserIdForBranchAsync(Guid branchId, CancellationToken cancellationToken = default)
        {
            return await _context.Branches
                .AsNoTracking()
                .Where(b => b.Id == branchId && !b.IsDeleted)
                .Select(b => (Guid?)b.Brand!.OwnerUserId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<BranchAdminListItemDto>> GetBranchAdminsAsync(Guid branchId, CancellationToken cancellationToken = default)
        {
            var ownerUserId = await GetBrandOwnerUserIdForBranchAsync(branchId, cancellationToken);

            var delegatedMaps = await _context.BranchAdminMaps
                .AsNoTracking()
                .Where(m => m.BranchId == branchId && !m.IsDeleted && m.Role == BranchStaffRole.Manager)
                .Select(m => new { m.UserId, m.Role })
                .ToListAsync(cancellationToken);

            var delegatedRoleMap = delegatedMaps.ToDictionary(x => x.UserId, x => x.Role);

            var idSet = new HashSet<Guid>(delegatedRoleMap.Keys);
            if (ownerUserId.HasValue)
                idSet.Add(ownerUserId.Value);

            if (idSet.Count == 0)
                return new List<BranchAdminListItemDto>();

            var users = await _context.Users
                .AsNoTracking()
                .Where(u => idSet.Contains(u.Id) && !u.IsDeleted)
                .OrderBy(u => u.UserName)
                .ToListAsync(cancellationToken);

            var items = users.Select(u =>
            {
                var isBrandOwner = ownerUserId.HasValue && u.Id == ownerUserId.Value;
                var isDelegatedAdmin = delegatedRoleMap.TryGetValue(u.Id, out var staffRole);

                var role = isBrandOwner
                    ? BranchUserRole.BrandOwner
                    : isDelegatedAdmin && staffRole == BranchStaffRole.Staff
                        ? BranchUserRole.Staff
                        : BranchUserRole.Manager;

                return new BranchAdminListItemDto
                {
                    UserId = u.Id,
                    UserName = u.UserName,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    IsBrandOwner = isBrandOwner,
                    IsDelegatedAdmin = isDelegatedAdmin,
                    Role = role
                };
            }).ToList();

            return items
                .OrderByDescending(i => i.IsBrandOwner)
                .ThenBy(i => i.UserName)
                .ToList();
        }

        public async Task<PaginatedResponse<BranchUserListItemDto>> GetBranchUsersAsync(
            Guid branchId,
            BranchUserFilterGroup filter,
            string? searchTerm,
            PaginatedRequest pagination,
            CancellationToken cancellationToken = default)
        {
            var pageNumber = Math.Max(1, pagination.PageNumber);
            var pageSize = Math.Clamp(pagination.PageSize, 1, 100);
            var now = DateTime.UtcNow;

            var ownerUserId = await GetBrandOwnerUserIdForBranchAsync(branchId, cancellationToken);

            var staffMaps = await _context.BranchAdminMaps
                .AsNoTracking()
                .Where(m => m.BranchId == branchId && !m.IsDeleted)
                .Select(m => new { m.UserId, m.Role })
                .ToListAsync(cancellationToken);

            var staffRoleMap = staffMaps.ToDictionary(x => x.UserId, x => x.Role);

            var checkedInUserIds = await _context.UserLocations
                .AsNoTracking()
                .Where(ul => ul.BranchId == branchId && !ul.IsDeleted)
                .Select(ul => ul.UserId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var checkedInSet = checkedInUserIds.ToHashSet();

            var activeBans = await _context.Set<Blacklist>()
                .AsNoTracking()
                .Where(b => b.BranchId == branchId
                    && !b.IsDeleted
                    && (b.FinishTime == null || b.FinishTime > now))
                .OrderByDescending(b => b.CreatedDate)
                .Select(b => new { b.UserId, b.Reason, b.FinishTime })
                .ToListAsync(cancellationToken);

            var activeBanMap = new Dictionary<Guid, ActiveBranchBanDto>();
            foreach (var ban in activeBans)
            {
                if (!activeBanMap.ContainsKey(ban.UserId))
                {
                    activeBanMap[ban.UserId] = new ActiveBranchBanDto
                    {
                        Reason = ban.Reason,
                        FinishTime = ban.FinishTime
                    };
                }
            }

            var candidateIds = new HashSet<Guid>();
            switch (filter)
            {
                case BranchUserFilterGroup.Banned:
                    candidateIds.UnionWith(activeBanMap.Keys);
                    break;

                case BranchUserFilterGroup.Manager:
                    foreach (var kvp in staffRoleMap)
                    {
                        if (kvp.Value == BranchStaffRole.Manager && !activeBanMap.ContainsKey(kvp.Key))
                            candidateIds.Add(kvp.Key);
                    }
                    break;

                case BranchUserFilterGroup.Staff:
                    foreach (var kvp in staffRoleMap)
                    {
                        if (kvp.Value == BranchStaffRole.Staff && !activeBanMap.ContainsKey(kvp.Key))
                            candidateIds.Add(kvp.Key);
                    }
                    break;

                case BranchUserFilterGroup.Customer:
                    foreach (var userId in checkedInSet)
                    {
                        if (ownerUserId.HasValue && ownerUserId.Value == userId)
                            continue;
                        if (staffRoleMap.ContainsKey(userId))
                            continue;
                        if (activeBanMap.ContainsKey(userId))
                            continue;
                        candidateIds.Add(userId);
                    }
                    break;

                case BranchUserFilterGroup.All:
                default:
                    if (ownerUserId.HasValue)
                        candidateIds.Add(ownerUserId.Value);
                    candidateIds.UnionWith(staffRoleMap.Keys);
                    candidateIds.UnionWith(checkedInSet);
                    candidateIds.UnionWith(activeBanMap.Keys);
                    break;
            }

            if (candidateIds.Count == 0)
                return new PaginatedResponse<BranchUserListItemDto>(new List<BranchUserListItemDto>(), 0, pageNumber, pageSize);

            var usersQuery = _context.Users
                .AsNoTracking()
                .Where(u => !u.IsDeleted && candidateIds.Contains(u.Id));

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var pattern = $"%{searchTerm.Trim()}%";
                usersQuery = usersQuery.Where(u =>
                    EF.Functions.ILike(u.UserName, pattern)
                    || EF.Functions.ILike(u.FirstName, pattern)
                    || EF.Functions.ILike(u.LastName, pattern)
                    || EF.Functions.ILike(u.FirstName + " " + u.LastName, pattern));
            }

            var matchedUsers = await usersQuery
                .Select(u => new
                {
                    u.Id,
                    u.UserName,
                    u.FirstName,
                    u.LastName,
                    u.FileId,
                    u.LastSeenAt
                })
                .ToListAsync(cancellationToken);

            var allItems = matchedUsers.Select(u =>
            {
                var isBrandOwner = ownerUserId.HasValue && u.Id == ownerUserId.Value;
                var role = ResolveBranchUserRole(u.Id, ownerUserId, staffRoleMap);
                var hasActiveBan = activeBanMap.TryGetValue(u.Id, out var activeBan);

                return new BranchUserListItemDto
                {
                    UserId = u.Id,
                    UserName = u.UserName,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    FileId = u.FileId,
                    Role = role,
                    IsBrandOwner = isBrandOwner,
                    IsCheckedIn = checkedInSet.Contains(u.Id),
                    LastSeenAt = u.LastSeenAt,
                    IsBanned = hasActiveBan,
                    ActiveBan = activeBan
                };
            })
            .OrderBy(x => x.IsBanned)
            .ThenByDescending(x => x.RoleRank)
            .ThenBy(x => x.UserName)
            .ToList();

            var totalCount = allItems.Count;
            var pagedItems = allItems
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new PaginatedResponse<BranchUserListItemDto>(pagedItems, totalCount, pageNumber, pageSize);
        }

        public async Task<BranchUserDetailDto?> GetBranchUserDetailAsync(
            Guid branchId,
            Guid targetUserId,
            CancellationToken cancellationToken = default)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == targetUserId && !u.IsDeleted)
                .Select(u => new
                {
                    u.Id,
                    u.UserName,
                    u.FirstName,
                    u.LastName,
                    u.FileId,
                    u.LastSeenAt
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (user == null)
                return null;

            var ownerUserId = await GetBrandOwnerUserIdForBranchAsync(branchId, cancellationToken);

            var staffRole = await _context.BranchAdminMaps
                .AsNoTracking()
                .Where(m => m.BranchId == branchId && m.UserId == targetUserId && !m.IsDeleted)
                .Select(m => (BranchStaffRole?)m.Role)
                .FirstOrDefaultAsync(cancellationToken);

            var checkInDate = await _context.UserLocations
                .AsNoTracking()
                .Where(ul => ul.BranchId == branchId && ul.UserId == targetUserId && !ul.IsDeleted)
                .Select(ul => (DateTime?)ul.CreatedDate)
                .FirstOrDefaultAsync(cancellationToken);

            var now = DateTime.UtcNow;
            var activeBan = await _context.Set<Blacklist>()
                .AsNoTracking()
                .Where(b => b.BranchId == branchId
                    && b.UserId == targetUserId
                    && !b.IsDeleted
                    && (b.FinishTime == null || b.FinishTime > now))
                .OrderByDescending(b => b.CreatedDate)
                .Select(b => new ActiveBranchBanDto
                {
                    Reason = b.Reason,
                    FinishTime = b.FinishTime
                })
                .FirstOrDefaultAsync(cancellationToken);

            var isBrandOwner = ownerUserId.HasValue && user.Id == ownerUserId.Value;
            var role = isBrandOwner
                ? BranchUserRole.BrandOwner
                : staffRole switch
                {
                    BranchStaffRole.Manager => BranchUserRole.Manager,
                    BranchStaffRole.Staff => BranchUserRole.Staff,
                    _ => BranchUserRole.Customer
                };

            return new BranchUserDetailDto
            {
                UserId = user.Id,
                UserName = user.UserName,
                FirstName = user.FirstName,
                LastName = user.LastName,
                FileId = user.FileId,
                Role = role,
                IsBrandOwner = isBrandOwner,
                IsCheckedIn = checkInDate.HasValue,
                CheckedInAt = checkInDate,
                LastSeenAt = user.LastSeenAt,
                IsBanned = activeBan != null,
                ActiveBan = activeBan
            };
        }

        private static BranchUserRole ResolveBranchUserRole(
            Guid userId,
            Guid? ownerUserId,
            IReadOnlyDictionary<Guid, BranchStaffRole> staffRoleMap)
        {
            if (ownerUserId.HasValue && ownerUserId.Value == userId)
                return BranchUserRole.BrandOwner;

            if (staffRoleMap.TryGetValue(userId, out var staffRole))
            {
                return staffRole == BranchStaffRole.Manager
                    ? BranchUserRole.Manager
                    : BranchUserRole.Staff;
            }

            return BranchUserRole.Customer;
        }

        public async Task<bool> IsUserBrandOwnerAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return await _context.Brands
                .AsNoTracking()
                .AnyAsync(b => b.OwnerUserId == userId, cancellationToken);
        }

        /// <summary>
        /// Tags Enum array kolonunda, seçilen tüm etiketleri aynı anda içeren (AND) şubeleri bırakır.
        /// </summary>
        private static IQueryable<Branch> ApplyTagFilter(IQueryable<Branch> query, IReadOnlyList<BranchTag>? tags)
        {
            if (tags == null || tags.Count == 0)
                return query;

            var distinctTags = tags.Distinct().ToArray();

            // PostgreSQL'de array containment (@>) veya tüm etiketleri içerme kontrolü
            return query.Where(b => distinctTags.All(t => b.Tags.Contains(t)));
        }
    }
}
