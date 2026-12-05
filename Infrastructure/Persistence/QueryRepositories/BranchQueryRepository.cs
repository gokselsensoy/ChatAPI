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
                // Brand owner veya herhangi bir şubede atanmış admin ise mesafe filtresi bypass edilir.
                skipGeoFilter = await _context.Brands.AsNoTracking().AnyAsync(b => b.OwnerUserId == userId, cancellationToken)
                    || await _context.BranchAdminMaps.AsNoTracking().AnyAsync(m => m.UserId == userId, cancellationToken);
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
                .Where(b => b.Id == branchId)
                .AnyAsync(b => b.Brand!.OwnerUserId == userId
                    || _context.BranchAdminMaps.Any(m => m.BranchId == branchId && m.UserId == userId),
                    cancellationToken);
        }

        public async Task<HashSet<Guid>> GetBranchPrivilegedUserIdsAsync(Guid branchId, CancellationToken cancellationToken = default)
        {
            var ownerUserId = await _context.Branches
                .AsNoTracking()
                .Where(b => b.Id == branchId)
                .Select(b => (Guid?)b.Brand!.OwnerUserId)
                .FirstOrDefaultAsync(cancellationToken);

            var mapped = await _context.BranchAdminMaps
                .AsNoTracking()
                .Where(m => m.BranchId == branchId)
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
                .Where(b => b.Id == branchId)
                .Select(b => (Guid?)b.Brand!.OwnerUserId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<BranchAdminListItemDto>> GetBranchAdminsAsync(Guid branchId, CancellationToken cancellationToken = default)
        {
            var ownerUserId = await GetBrandOwnerUserIdForBranchAsync(branchId, cancellationToken);

            var delegatedIds = await _context.BranchAdminMaps
                .AsNoTracking()
                .Where(m => m.BranchId == branchId)
                .Select(m => m.UserId)
                .ToListAsync(cancellationToken);

            var idSet = new HashSet<Guid>(delegatedIds);
            if (ownerUserId.HasValue)
                idSet.Add(ownerUserId.Value);

            if (idSet.Count == 0)
                return new List<BranchAdminListItemDto>();

            var delegatedSet = delegatedIds.ToHashSet();

            var users = await _context.Users
                .AsNoTracking()
                .Where(u => idSet.Contains(u.Id))
                .OrderBy(u => u.UserName)
                .ToListAsync(cancellationToken);

            var items = users.Select(u => new BranchAdminListItemDto
            {
                UserId = u.Id,
                UserName = u.UserName,
                FirstName = u.FirstName,
                LastName = u.LastName,
                IsBrandOwner = ownerUserId.HasValue && u.Id == ownerUserId.Value,
                IsDelegatedAdmin = delegatedSet.Contains(u.Id)
            }).ToList();

            return items
                .OrderByDescending(i => i.IsBrandOwner)
                .ThenBy(i => i.UserName)
                .ToList();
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
