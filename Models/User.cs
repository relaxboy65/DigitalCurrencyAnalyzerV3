using System;

namespace DigitalCurrencyAnalyzerV3.Models
{
    public class User
    {
        public int Id { get; set; }

        // هویت کاربر
        public string Username { get; set; } = "";

        // پسورد باید هش‌شده ذخیره شود
        public string PasswordHash { get; set; } = "";

        // اطلاعات تماس (در این سناریو اجباری نیستند، ولی اگر قبلاً استفاده شده‌اند نگه می‌داریم)
        public string Email { get; set; } = "";
        public string Mobile { get; set; } = "";

        // اطلاعات پروفایل
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";

        // نقش کاربری
        public string Role { get; set; } = "User";

        // زمان‌بندی ایجاد/به‌روزرسانی
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedAt { get; set; }

        // -------------------------------
        // 🔑 فیلدهای جدید برای Authenticator (TOTP)
        // -------------------------------

        /// <summary>
        /// کلید مخفی TOTP که برای تولید کدهای Authenticator استفاده می‌شود.
        /// پیشنهاد: در زمان ذخیره رمزنگاری شود (مثلاً با کلید برنامه).
        /// </summary>
        public string AuthenticatorSecret { get; set; } = "";

        /// <summary>
        /// آیا کاربر Authenticator را فعال کرده است؟
        /// </summary>
        public bool IsAuthenticatorEnabled { get; set; } = false;

    }
}
