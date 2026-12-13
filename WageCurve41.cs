using System;

namespace HockeyOffice
{
    // See Calibration41.md. This is a market prior for an annual guarantee,
    // including reported commercial pay. It is not a cap charge or a buyout.
    public static class WageCurve41
    {
        /// <summary>Typical annual guarantee in millions of roubles.
        /// Role 0 = goalie, 1 = defender, 2 = forward.</summary>
        public static double Estimate(int overall, int age, int role)
        {
            double rating = Math.Max(0, Math.Min(99, overall));
            double years = Math.Max(18, Math.Min(40, age));
            double x = (Math.Max(66.0, Math.Min(91.0, rating)) - 79.0) / 5.0;
            double logPay = 3.5135226143357614
                          + 0.4703824593511976 * x
                          - 0.1341707208387317 * Math.Max(0.0, x)
                          + 0.6582488657843191 * Math.Min(0.0, years - 26.0) / 5.0
                          + 0.3127176000998170 * Math.Min(5.0, Math.Max(0.0, years - 26.0)) / 5.0
                          - 0.2511818931007038 * Math.Max(0.0, years - 31.0) / 5.0;
            if (role == 0) logPay -= 0.0524175614218179 + 0.2194531408736393 * x;
            if (role == 1) logPay -= 0.0676918501033611 + 0.0431402813252209 * x;

            // No observed ratings outside 66..91. Continue with the steepest
            // fitted lower slope for prospects and the gentlest upper slope
            // for stars, avoiding runaway extrapolation at either end.
            if (rating < 66.0) logPay += 0.0940764918702395 * (rating - 66.0);
            if (rating > 91.0) logPay += 0.0233517195277453 * (rating - 91.0);
            return Math.Max(1.0, Math.Exp(logPay));
        }
    }
}
