namespace HockeyOffice
{
    // One read-only integration point for G6.5. PayMonth remains the sole payer.
    internal struct Funding65
    {
        internal readonly long Total, Region, Partners;
        internal Funding65(long total,long region,long partners)
        { Total=total; Region=region; Partners=partners; }
    }
    public partial class Career
    {
        internal Funding65 MonthlyFunding65(int t)
        {
            var profile=ProfileFor(t);
            long month=AnnualSupport(t)/12;
            long region=month*profile.Public/(profile.Owner+profile.Public);
            return new Funding65(month,region,PartnerMonth6(t));
        }
    }
}
