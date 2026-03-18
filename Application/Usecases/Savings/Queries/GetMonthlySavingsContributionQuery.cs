using FinanceHelper.Application.Services.User;
using FinanceHelper.Application.Services.Savings;
using FinanceHelper.Domain.Objects.Accounts;
using MediatR;
using Microsoft.VisualBasic;
using FinanceHelper.Application.Extensions.Date;

namespace FinanceHelper.Application.Usecases.Savings.Queries
{
    public class GetMonthlySavingsContribution : IRequest<MonthlySavingsContributionData>
    {
        public int? TaxYear { get; set; }
    }

    public class MonthlySavingsContributionData
    {
        public int TaxYear { get; set; }
        public List<MonthlySavingsData> MonthlyData { get; set; } = new();
        public decimal TotalContributions { get; set; }
        public decimal AverageMonthlyContribution { get; set; }
        public DateTime TaxYearStart { get; set; }
        public DateTime TaxYearEnd { get; set; }
    }

    public class MonthlySavingsData
    {
        public int Month { get; set; }
        public string MonthName { get; set; }
        public decimal Deposits { get; set; }
        public decimal Withdrawals { get; set; }
        public decimal NetContribution { get; set; }
        public DateTime MonthStart { get; set; }
    }

    public class GetMonthlySavingsContributionQueryHandler(
        IUserAccountService userAccountService,
        ISavingService savingService)
        : IRequestHandler<GetMonthlySavingsContribution, MonthlySavingsContributionData>
    {
        public async Task<MonthlySavingsContributionData> Handle(GetMonthlySavingsContribution request, CancellationToken cancellationToken)
        {
            var userId = userAccountService.GetCurrent();

            if (userId == 0)
            {
                return new MonthlySavingsContributionData();
            }

            var savings = await savingService.GetAllByUserIdCacheAsync(userId);

            if (savings == null || savings.Count == 0)
            {
                return new MonthlySavingsContributionData();
            }

            var taxYear = request.TaxYear ?? FinancialDateExtension.GetCurrentTaxYear();
            var taxYearStart = FinancialDateExtension.GetTaxYearStartDate(taxYear);
            var taxYearEnd = FinancialDateExtension.GetTaxYearEndDate(taxYear);

            var monthlyData = new List<MonthlySavingsData>();

            for (int month = 0; month < 12; month++)
            {
                var monthDate = taxYearStart.AddMonths(month);
                var nextMonthDate = monthDate.AddMonths(1);

                var deposits = savings
                    .SelectMany(s => s.Transactions)
                    .Where(t => t.TransactionDate >= monthDate && t.TransactionDate < nextMonthDate && t.Type == TransactionType.Deposit)
                    .Sum(t => t.Amount);

                var withdrawals = savings
                    .SelectMany(s => s.Transactions)
                    .Where(t => t.TransactionDate >= monthDate && t.TransactionDate < nextMonthDate && t.Type == TransactionType.Withdrawal)
                    .Sum(t => t.Amount);

                var monthName = monthDate.ToString("MMM");

                monthlyData.Add(new MonthlySavingsData
                {
                    Month = month + 1,
                    MonthName = monthName,
                    Deposits = deposits,
                    Withdrawals = withdrawals,
                    NetContribution = deposits - withdrawals,
                    MonthStart = monthDate
                });
            }

            var totalContributions = monthlyData.Sum(m => m.NetContribution);
            var nonZeroMonths = monthlyData.Count(m => m.NetContribution != 0);
            var averageMonthlyContribution = nonZeroMonths > 0 ? totalContributions / nonZeroMonths : 0;

            return new MonthlySavingsContributionData
            {
                TaxYear = taxYear,
                MonthlyData = monthlyData,
                TotalContributions = totalContributions,
                AverageMonthlyContribution = averageMonthlyContribution,
                TaxYearStart = taxYearStart,
                TaxYearEnd = taxYearEnd
            };
        }
    }
}
