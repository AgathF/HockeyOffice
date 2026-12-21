namespace HockeyOffice
{
    // RC10 control only. New careers settle Bills through Payments65.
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
            if(Active65)return new Funding65(0,0,0);
            var profile=ProfileFor(t);
            long month=AnnualSupport(t)/12;
            long region=month*profile.Public/(profile.Owner+profile.Public);
            return new Funding65(month,region,PartnerMonth6(t));
        }
    }
}
