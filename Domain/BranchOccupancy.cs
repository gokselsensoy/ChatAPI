namespace Domain
{
    /// <summary>
    /// Şube yoğunluğu hesaplama kuralları.
    /// Mekandaki herkes uygulamayı kullanmadığı için mutlak kapasite oranı yerine
    /// şubenin "şu anki" uygulama kullanıcısı sayısı, kendi geçmişindeki aynı gün/saat ortalamasıyla kıyaslanır.
    /// Yeterli geçmiş yoksa mutlak kişi sayısına göre basit eşikler kullanılır.
    /// </summary>
    public static class BranchOccupancy
    {
        /// <summary>
        /// Bu süreden eski check-in'ler aktif sayılmaz (uygulamayı kapatıp çıkış yapmadan gidenler için).
        /// </summary>
        public static readonly TimeSpan ActiveCheckInWindow = TimeSpan.FromHours(4);

        /// <summary>
        /// Karşılaştırma için geriye doğru bakılan hafta sayısı (aynı gün ve saat).
        /// </summary>
        public const int HistoryWeeks = 4;

        /// <summary>
        /// Geçmiş ortalaması bu değerin altındaysa göreli hesap güvenilir değildir; mutlak eşiklere dönülür.
        /// </summary>
        public const double MinBaselineForRelative = 2.0;

        /// <summary>
        /// Mutlak modda kişi başına eklenen yoğunluk puanı (1 kişi = 10).
        /// </summary>
        public const int FallbackLevelPerUser = 10;

        public const int CalmMaxLevel = 30;
        public const int ModerateMaxLevel = 70;

        /// <summary>
        /// 0-100 arası yoğunluk seviyesi döner.
        /// Göreli modda 50 = "bu saat için şubenin normali".
        /// </summary>
        public static int CalculateLevel(int activeUserCount, double baselineAverage)
        {
            if (activeUserCount <= 0)
                return 0;

            double level = baselineAverage >= MinBaselineForRelative
                ? activeUserCount / baselineAverage * 50
                : activeUserCount * FallbackLevelPerUser;

            return (int)Math.Clamp(Math.Round(level), 0, 100);
        }

        public static string GetLabel(int level)
        {
            if (level <= CalmMaxLevel) return "Sakin";
            if (level <= ModerateMaxLevel) return "Hareketli";
            return "Çok Yoğun";
        }
    }
}
