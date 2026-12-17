using System.Security.Cryptography;

namespace RestoranProje1.Services
{
    // Şifreleri düz metin yerine tuzlu PBKDF2 özeti olarak saklar.
    // Sonuç 47 karakterdir; mevcut nvarchar(50) sütununa sığar (migration gerekmez).
    public static class SifreHelper
    {
        private const string Onek = "P1$";
        private const int Tekrar = 210_000;

        public static string Hashle(string sifre)
        {
            var tuz = RandomNumberGenerator.GetBytes(16);
            var ozet = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Tekrar, HashAlgorithmName.SHA512, 17);
            return Onek + Convert.ToBase64String(tuz.Concat(ozet).ToArray());
        }

        public static bool OzetMi(string kayitli) => kayitli.StartsWith(Onek) && kayitli.Length == 47;

        public static bool Dogrula(string sifre, string kayitli)
        {
            if (string.IsNullOrEmpty(sifre) || string.IsNullOrEmpty(kayitli)) return false;
            if (!OzetMi(kayitli)) return sifre == kayitli; // eski düz metin kayıt, girişte dönüştürülür

            var veri = Convert.FromBase64String(kayitli.Substring(Onek.Length));
            var ozet = Rfc2898DeriveBytes.Pbkdf2(sifre, veri.AsSpan(0, 16), Tekrar, HashAlgorithmName.SHA512, 17);
            return CryptographicOperations.FixedTimeEquals(ozet, veri.AsSpan(16));
        }
    }
}
