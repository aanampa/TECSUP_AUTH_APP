using OtpNet;
using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace AuthProject.Services
{
    public class GoogleAuthService
    {
        private readonly NLogService _logger;

        public GoogleAuthService(NLogService logger)
        {
            _logger = logger;
        }

        public string GenerateSecretKey()
        {
            var secretKey = KeyGeneration.GenerateRandomKey(20);
            return Base32Encoding.ToString(secretKey);
        }

        public string GenerateQrCodeUrl(string email, string secretKey, string appName = "AuthProject")
        {
            var encodedEmail = Uri.EscapeDataString(email);
            var encodedAppName = Uri.EscapeDataString(appName);

            return $"otpauth://totp/{encodedAppName}:{encodedEmail}?secret={secretKey}&issuer={encodedAppName}&algorithm=SHA1&digits=6&period=30";
        }

        public byte[] GenerateQrCodeImage(string qrCodeUrl)
        {
            try
            {
                using var qrGenerator = new QRCodeGenerator();
                using var qrCodeData = qrGenerator.CreateQrCode(qrCodeUrl, QRCodeGenerator.ECCLevel.Q);
                using var qrCode = new PngByteQRCode(qrCodeData);
                return qrCode.GetGraphic(20);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error generando QR code: {ex.Message}", ex);
                return Array.Empty<byte>();
            }
        }

        public bool ValidateCode(string secretKey, string code)
        {
            try
            {
                if (string.IsNullOrEmpty(secretKey) || string.IsNullOrEmpty(code))
                    return false;

                var keyBytes = Base32Encoding.ToBytes(secretKey);
                var totp = new Totp(keyBytes);

                long timeStepMatched;
                var isValid = totp.VerifyTotp(code, out timeStepMatched, VerificationWindow.RfcSpecifiedNetworkDelay);

                return isValid;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error validando código Google Auth: {ex.Message}", ex);
                return false;
            }
        }

        public string GetCurrentCode(string secretKey)
        {
            try
            {
                if (string.IsNullOrEmpty(secretKey))
                    return string.Empty;

                var keyBytes = Base32Encoding.ToBytes(secretKey);
                var totp = new Totp(keyBytes);
                return totp.ComputeTotp();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error obteniendo código actual: {ex.Message}", ex);
                return string.Empty;
            }
        }

        public int GetRemainingSeconds()
        {
            var epoch = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return 30 - (int)(epoch % 30);
        }
    }
}