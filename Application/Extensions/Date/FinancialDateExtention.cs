namespace FinanceHelper.Application.Extensions.Date;

public static class FinancialDateExtension
{
    public static int GetCurrentTaxYear()
    {
        var today = DateTime.UtcNow;
        return today.Month >= 4 ? today.Year : today.Year - 1;
    }

    public static DateTime GetTaxYearStartDate(int taxYear)
        => new DateTime(taxYear, 4, 6);

    public static DateTime GetTaxYearEndDate(int taxYear)
        => new DateTime(taxYear + 1, 4, 5);
}