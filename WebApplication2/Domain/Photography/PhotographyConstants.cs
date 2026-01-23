namespace WebApplication2.Domain.Photography;

public enum ClientTier
{
    Bronze = 0,
    Silver = 1,
    Gold = 2
}

public enum StudioSpaceType
{
    DaylightStudio = 0,
    BlackoutStudio = 1,
    ProductTabletop = 2
}

public static class PhotographyPricingConstants
{
    public const int FullDayHours = 8;

    public const decimal FullDayDiscountRate = 0.10m;

    public const decimal GoldTierDiscountRate = 0.15m;

    public const decimal PremiumHourSurchargeAmountPerHour = 20.00m;

    public const decimal AssistantHourlyRate = 25.00m;

    public const decimal OrientationSessionFee = 30.00m;
}