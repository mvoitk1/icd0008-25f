using System;
using System.Collections.Generic;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Domain.Photography;

public class AssistantMatchingService
{
    private readonly AssistantRepository _assistantRepository;
    private readonly ShootTypeRepository _shootTypeRepository;
    private readonly AvailabilityService _availabilityService;

    public AssistantMatchingService(
        AssistantRepository assistantRepository,
        ShootTypeRepository shootTypeRepository,
        AvailabilityService availabilityService)
    {
        if (assistantRepository == null) throw new ArgumentNullException(nameof(assistantRepository));
        if (shootTypeRepository == null) throw new ArgumentNullException(nameof(shootTypeRepository));
        if (availabilityService == null) throw new ArgumentNullException(nameof(availabilityService));

        _assistantRepository = assistantRepository;
        _shootTypeRepository = shootTypeRepository;
        _availabilityService = availabilityService;
    }

    public List<Assistant> GetAvailableAssistantsForShoot(int shootTypeId, DateTime start, DateTime end)
    {
        if (end <= start)
        {
            throw new ArgumentException("End must be greater than start.", nameof(end));
        }

        ShootType? shootType = _shootTypeRepository.GetById(shootTypeId);
        if (shootType == null)
        {
            return new List<Assistant>();
        }

        string shootTypeName = shootType.Name ?? string.Empty;

        List<Assistant> assistants = _assistantRepository.GetAll();
        List<Assistant> result = new();

        foreach (var assistant in assistants)
        {
            if (assistant == null)
            {
                continue;
            }

            if (!assistant.IsActive)
            {
                continue;
            }

            if (!AssistantMatchesShootType(assistant, shootTypeId, shootTypeName))
            {
                continue;
            }

            if (!_availabilityService.IsAssistantAvailable(assistant.Id, start, end))
            {
                continue;
            }

            result.Add(assistant);
        }

        return result;
    }

    private static bool AssistantMatchesShootType(Assistant assistant, int shootTypeId, string shootTypeName)
    {
        string skills = assistant.Skills ?? string.Empty;

        if (skills.Length == 0)
        {
            return false;
        }

        if (ContainsTokenIgnoreCase(skills, shootTypeName))
        {
            return true;
        }

        if (ContainsTokenIgnoreCase(skills, shootTypeId.ToString()))
        {
            return true;
        }

        return false;
    }

    private static bool ContainsTokenIgnoreCase(string haystack, string needle)
    {
        if (string.IsNullOrWhiteSpace(needle))
        {
            return false;
        }

        return haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}