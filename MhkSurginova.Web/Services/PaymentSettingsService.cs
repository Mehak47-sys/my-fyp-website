using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class PaymentSettingsService(AppDbContext dbContext) : IPaymentSettingsService
{
    public async Task<PaymentInstructionsViewModel> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var settings = await dbContext.PaymentSettings.OrderBy(setting => setting.Id).FirstAsync(cancellationToken);
        return Map(settings);
    }

    public async Task<PaymentSettingsViewModel> GetAdminViewAsync(CancellationToken cancellationToken = default)
    {
        var settings = await dbContext.PaymentSettings.OrderBy(setting => setting.Id).FirstAsync(cancellationToken);

        return new PaymentSettingsViewModel
        {
            Input = new AdminPaymentSettingsInputModel
            {
                Id = settings.Id,
                PaymentInstructionTitle = settings.PaymentInstructionTitle,
                PaymentInstructionText = settings.PaymentInstructionText,
                AccountTitle = settings.AccountTitle,
                AccountNumber = settings.AccountNumber,
                BankName = settings.BankName,
                TransferNote = settings.TransferNote,
                OrderConfirmationNote = settings.OrderConfirmationNote,
                SupportEmail = settings.SupportEmail,
                SupportPhone = settings.SupportPhone
            }
        };
    }

    public async Task SaveAsync(AdminPaymentSettingsInputModel input, CancellationToken cancellationToken = default)
    {
        var settings = await dbContext.PaymentSettings.FirstAsync(setting => setting.Id == input.Id, cancellationToken);
        settings.PaymentInstructionTitle = input.PaymentInstructionTitle;
        settings.PaymentInstructionText = input.PaymentInstructionText;
        settings.AccountTitle = input.AccountTitle;
        settings.AccountNumber = input.AccountNumber;
        settings.BankName = input.BankName;
        settings.TransferNote = input.TransferNote;
        settings.OrderConfirmationNote = input.OrderConfirmationNote;
        settings.SupportEmail = input.SupportEmail;
        settings.SupportPhone = input.SupportPhone;
        settings.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static PaymentInstructionsViewModel Map(Models.Domain.PaymentSettings settings) =>
        new()
        {
            Title = settings.PaymentInstructionTitle,
            InstructionText = settings.PaymentInstructionText,
            AccountTitle = settings.AccountTitle,
            AccountNumber = settings.AccountNumber,
            BankName = settings.BankName,
            TransferNote = settings.TransferNote,
            OrderConfirmationNote = settings.OrderConfirmationNote,
            SupportEmail = settings.SupportEmail,
            SupportPhone = settings.SupportPhone
        };
}
