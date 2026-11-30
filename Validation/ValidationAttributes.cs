using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace LaundryServiceAPI.Validation
{
    public sealed class FullNameAttribute : StringLengthAttribute
    {
        public FullNameAttribute() : base(100)
        {
            MinimumLength = 2;
            ErrorMessage = "Họ và tên phải từ 2 đến 100 ký tự.";
        }
    }

    public sealed class UserEmailAttribute : ValidationAttribute
    {
        public UserEmailAttribute()
        {
            ErrorMessage = "Email không đúng định dạng hoặc vượt quá 254 ký tự.";
        }

        public override bool IsValid(object? value)
        {
            if (value is null || value is string { Length: 0 })
            {
                return true;
            }

            return value is string email
                && email.Length <= 254
                && email == email.Trim()
                && new EmailAddressAttribute().IsValid(email);
        }
    }

    public sealed class UserPasswordAttribute : StringLengthAttribute
    {
        public UserPasswordAttribute() : base(128)
        {
            MinimumLength = 6;
            ErrorMessage = "Mật khẩu phải từ 6 đến 128 ký tự.";
        }
    }

    public sealed class PositiveIdAttribute : RangeAttribute
    {
        public PositiveIdAttribute() : base(1, int.MaxValue)
        {
            ErrorMessage = "ID phải là số nguyên lớn hơn 0.";
        }
    }

    public sealed class ServicePriceAttribute : RangeAttribute
    {
        public ServicePriceAttribute() : base(typeof(decimal), "1000", "1000000")
        {
            ParseLimitsInInvariantCulture = true;
            ErrorMessage = "Giá tiền phải từ 1,000 đến 1,000,000 VNĐ.";
        }
    }

    public sealed class NonNegativeAmountAttribute : RangeAttribute
    {
        public NonNegativeAmountAttribute()
            : base(typeof(decimal), "0", "9999999999999999.99")
        {
            ParseLimitsInInvariantCulture = true;
            ErrorMessage = "Tổng tiền phải từ 0 đến 9,999,999,999,999,999.99.";
        }
    }

    public sealed class DecimalPlacesAttribute : ValidationAttribute
    {
        public int Places { get; }

        public DecimalPlacesAttribute(int places)
        {
            if (places < 0 || places > 28)
            {
                throw new ArgumentOutOfRangeException(nameof(places));
            }

            Places = places;
            ErrorMessage = $"Số tiền chỉ được có tối đa {places} chữ số thập phân.";
        }

        public override bool IsValid(object? value)
        {
            return value is null
                || value is decimal amount && decimal.Round(amount, Places) == amount;
        }
    }

    /// <summary>
    /// Kiểm tra số điện thoại di động Việt Nam gồm 10 chữ số.
    /// Kết hợp với RequiredAttribute nếu trường bắt buộc nhập.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class VietnamesePhoneAttribute : ValidationAttribute
    {
        public VietnamesePhoneAttribute()
        {
            ErrorMessage = "Số điện thoại không hợp lệ.";
        }

        public override bool IsValid(object? value)
        {
            if (value is null || value is string { Length: 0 })
            {
                return true;
            }

            return value is string phone
                && Regex.IsMatch(phone, @"\A0[35789][0-9]{8}\z");
        }
    }
}
