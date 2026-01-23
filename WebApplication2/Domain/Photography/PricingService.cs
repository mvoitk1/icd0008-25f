using System;
using System.Collections.Generic;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Domain.Photography;

public class PricingService
{
    private readonly ClientRepository _clientRepository;
    private readonly StudioSpaceRepository _studioSpaceRepository;
    private readonly EquipmentRepository _equipmentRepository;

    public PricingService(
        ClientRepository clientRepository,
        StudioSpaceRepository studioSpaceRepository,
        EquipmentRepository equipmentRepository)
    {
        if (clientRepository == null) throw new ArgumentNullException(nameof(clientRepository));
        if (studioSpaceRepository == null) throw new ArgumentNullException(nameof(studioSpaceRepository));
        if (equipmentRepository == null) throw new ArgumentNullException(nameof(equipmentRepository));

        _clientRepository = clientRepository;
        _studioSpaceRepository = studioSpaceRepository;
        _equipmentRepository = equipmentRepository;
    }

    public PricingResult CalculatePrice(
        int clientId,
        int studioSpaceId,
        DateTime start,
        DateTime end,
        List<BookingAssistant> assistants,
        List<BookingEquipment> equipment)
    {
        if (end <= start)
        {
            throw new ArgumentException("End must be greater than start.", nameof(end));
        }

        if (assistants == null) throw new ArgumentNullException(nameof(assistants));
        if (equipment == null) throw new ArgumentNullException(nameof(equipment));

        Client? client = _clientRepository.GetById(clientId);
        if (client == null)
        {
            throw new ArgumentException("Client not found.", nameof(clientId));
        }

        StudioSpace? studioSpace = _studioSpaceRepository.GetById(studioSpaceId);
        if (studioSpace == null)
        {
            throw new ArgumentException("Studio space not found.", nameof(studioSpaceId));
        }

        decimal durationHours = CalculateTotalHours(start, end);

        decimal baseStudioPrice = studioSpace.HourlyRate * durationHours;

        var discounts = new List<PricingAdjustment>();
        var surcharges = new List<PricingAdjustment>();

        decimal total = baseStudioPrice;

        if (durationHours >= PhotographyPricingConstants.FullDayHours)
        {
            decimal discount = RoundMoney(total * PhotographyPricingConstants.FullDayDiscountRate);
            if (discount != 0m)
            {
                discounts.Add(new PricingAdjustment("FullDayDiscount", -discount));
                total -= discount;
            }
        }

        if (IsGoldTier(client))
        {
            decimal discount = RoundMoney(total * PhotographyPricingConstants.GoldTierDiscountRate);
            if (discount != 0m)
            {
                discounts.Add(new PricingAdjustment("GoldTierDiscount", -discount));
                total -= discount;
            }
        }

        if (IsDaylightStudio(studioSpace))
        {
            decimal premiumHours = CalculatePremiumHours(start, end);
            if (premiumHours > 0m)
            {
                decimal premiumSurcharge = RoundMoney(premiumHours * PhotographyPricingConstants.PremiumHourSurchargeAmountPerHour);
                if (premiumSurcharge != 0m)
                {
                    surcharges.Add(new PricingAdjustment("PremiumHoursSurcharge", premiumSurcharge));
                    total += premiumSurcharge;
                }
            }
        }

        if (assistants.Count > 0)
        {
            decimal assistantHoursTotal = 0m;

            foreach (var bookingAssistant in assistants)
            {
                if (bookingAssistant == null)
                {
                    continue;
                }

                if (bookingAssistant.Hours > 0m)
                {
                    assistantHoursTotal += bookingAssistant.Hours;
                }
            }

            if (assistantHoursTotal > 0m)
            {
                decimal assistantCost = RoundMoney(assistantHoursTotal * PhotographyPricingConstants.AssistantHourlyRate);
                if (assistantCost != 0m)
                {
                    surcharges.Add(new PricingAdjustment("AssistantCost", assistantCost));
                    total += assistantCost;
                }
            }
        }

        bool orientationRequired = false;
        if (equipment.Count > 0)
        {
            decimal equipmentCost = 0m;

            foreach (var bookingEquipment in equipment)
            {
                if (bookingEquipment == null)
                {
                    continue;
                }

                if (bookingEquipment.Quantity <= 0)
                {
                    continue;
                }

                Equipment? equipmentEntity = _equipmentRepository.GetById(bookingEquipment.EquipmentId);
                if (equipmentEntity == null)
                {
                    continue;
                }

                if (equipmentEntity.RequiresTraining)
                {
                    orientationRequired = true;
                }

                decimal perUnitRate = equipmentEntity.HourlyRate;

                if (bookingEquipment.RateOverride.HasValue)
                {
                    perUnitRate = bookingEquipment.RateOverride.Value;
                }

                if (durationHours >= PhotographyPricingConstants.FullDayHours && equipmentEntity.DayRate.HasValue)
                {
                    perUnitRate = equipmentEntity.DayRate.Value;
                }
                else
                {
                    perUnitRate = perUnitRate * durationHours;
                }

                equipmentCost += perUnitRate * bookingEquipment.Quantity;
            }

            equipmentCost = RoundMoney(equipmentCost);
            if (equipmentCost != 0m)
            {
                surcharges.Add(new PricingAdjustment("EquipmentRentalCost", equipmentCost));
                total += equipmentCost;
            }
        }

        if (orientationRequired)
        {
            decimal fee = PhotographyPricingConstants.OrientationSessionFee;
            if (fee != 0m)
            {
                surcharges.Add(new PricingAdjustment("OrientationSessionFee", fee));
                total += fee;
            }
        }

        return new PricingResult(baseStudioPrice, discounts, surcharges, RoundMoney(total));
    }

    private static decimal CalculateTotalHours(DateTime start, DateTime end)
    {
        decimal hours = (decimal)(end - start).TotalHours;
        if (hours < 0m)
        {
            hours = 0m;
        }

        return hours;
    }

    private static decimal CalculatePremiumHours(DateTime start, DateTime end)
    {
        DateTime dayStart = start.Date;
        DateTime premiumStart = dayStart.AddHours(8);
        DateTime premiumEnd = dayStart.AddHours(10);

        DateTime overlapStart = start > premiumStart ? start : premiumStart;
        DateTime overlapEnd = end < premiumEnd ? end : premiumEnd;

        if (overlapEnd <= overlapStart)
        {
            return 0m;
        }

        return (decimal)(overlapEnd - overlapStart).TotalHours;
    }

    private static bool IsGoldTier(Client client)
    {
        string tier = client.TierStatus ?? string.Empty;
        return tier.Equals(ClientTier.Gold.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDaylightStudio(StudioSpace studioSpace)
    {
        string attributes = studioSpace.Attributes ?? string.Empty;
        if (attributes.Equals(StudioSpaceType.DaylightStudio.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (attributes.IndexOf(StudioSpaceType.DaylightStudio.ToString(), StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        return false;
    }

    private static decimal RoundMoney(decimal value)
    {
        return decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    public class PricingResult
    {
        public PricingResult(
            decimal basePrice,
            List<PricingAdjustment> discountsApplied,
            List<PricingAdjustment> surchargesApplied,
            decimal finalPrice)
        {
            BasePrice = basePrice;
            DiscountsApplied = discountsApplied ?? new List<PricingAdjustment>();
            SurchargesApplied = surchargesApplied ?? new List<PricingAdjustment>();
            FinalPrice = finalPrice;
        }

        public decimal BasePrice { get; }

        public List<PricingAdjustment> DiscountsApplied { get; }

        public List<PricingAdjustment> SurchargesApplied { get; }

        public decimal FinalPrice { get; }
    }

    public class PricingAdjustment
    {
        public PricingAdjustment(string name, decimal amount)
        {
            Name = name ?? string.Empty;
            Amount = amount;
        }

        public string Name { get; }

        public decimal Amount { get; }
    }
}