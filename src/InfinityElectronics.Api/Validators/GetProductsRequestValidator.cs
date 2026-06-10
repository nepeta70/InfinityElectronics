using FluentValidation;
using InfinityElectronics.Api.Models;

namespace InfinityElectronics.Api.Validators;

public sealed class GetProductsRequestValidator : AbstractValidator<GetProductsRequest>
{
    public GetProductsRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("page must be >= 1");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("pageSize must be between 1 and 100");

        RuleFor(x => x)
            .Must(x => x.MinPrice <= x.MaxPrice)
            .WithName("MaxPrice")
            .WithMessage("minPrice must be <= maxPrice")
            .When(x => x.MinPrice.HasValue && x.MaxPrice.HasValue);
    }
}