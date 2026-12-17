namespace Checkout.Services;

/// <summary>Cấu hình phí hoa hồng nền tảng (appsettings: "Platform").</summary>
public class PlatformOptions
{
    public const string Section = "Platform";

    /// <summary>Tỷ lệ hoa hồng trên giá trị vé, Organizer chịu. 0.08 = 8%.</summary>
    public decimal CommissionRate { get; set; } = 0.08m;

    /// <summary>Phí = tổng tiền vé × tỷ lệ, làm tròn đến đồng. Vé miễn phí thì phí = 0.</summary>
    public decimal Calculate(decimal ticketTotal) =>
        ticketTotal <= 0 ? 0 : Math.Round(ticketTotal * CommissionRate, 0, MidpointRounding.AwayFromZero);
}
