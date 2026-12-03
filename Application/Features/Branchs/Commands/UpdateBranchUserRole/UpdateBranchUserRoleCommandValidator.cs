using Domain.Enums;
using FluentValidation;

namespace Application.Features.Branchs.Commands.UpdateBranchUserRole
{
    public class UpdateBranchUserRoleCommandValidator : AbstractValidator<UpdateBranchUserRoleCommand>
    {
        public UpdateBranchUserRoleCommandValidator()
        {
            RuleFor(x => x.BranchId)
                .NotEmpty().WithMessage("Şube bilgisi gereklidir.");

            RuleFor(x => x.TargetUserId)
                .NotEmpty().WithMessage("Kullanıcı bilgisi gereklidir.");

            RuleFor(x => x.Role)
                .IsInEnum().WithMessage("Geçersiz kullanıcı rolü.")
                .NotEqual(BranchUserRole.BrandOwner)
                .WithMessage("Marka sahibi rolü bu ekrandan atanamaz.");
        }
    }
}
