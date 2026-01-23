using System;
using FluentValidation;
using WebApplication2.Pages.Bookings;

namespace WebApplication2.Validators;

public sealed class CreateBookingInputModelValidator : AbstractValidator<CreateModel.CreateBookingInputModel>
{
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);

    public CreateBookingInputModelValidator()
    {
        RuleFor(x => x.End)
            .GreaterThan(x => x.Start)
            .WithMessage("End time must be later than start time.");

        RuleFor(x => x)
            .Must(x => (x.End - x.Start) > TimeSpan.Zero)
            .WithMessage("Booking duration must be greater than 0.");

        RuleFor(x => x)
            .Must(x => (x.End - x.Start) <= MaxDuration)
            .WithMessage("Booking duration cannot exceed 8 hours.");
    }
}