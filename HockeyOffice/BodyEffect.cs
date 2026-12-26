using System.Linq;

namespace HockeyOffice
{
	internal struct BodyEffect
	{
		internal readonly double Skating;

		internal readonly double Strength;

		internal readonly double Reach;

		internal readonly double Acceleration;

		internal readonly double Load;

		internal readonly double Coverage;

		internal BodyEffect(Player p)
		{
			p.PreparePhysique();
			double cm = p.HeightCm - Measurements.Height(p);
			double kg = p.BaseWeightKg - Measurements.Weight(p);
			double muscle = p.MuscleChangeKg, fat = p.FatChangeKg;
			bool goalie = p.Position == "Вратарь";
			// Measured opening profiles already include skating, strength and balance.
			// Their physical skill modifiers use only changes since the observation.
			bool measured = p.Profile31?.Origin341!=null && p.VerifiedSize41;
			double dKg = measured ? (p.MeasuredKg9>0 ? p.BaseWeightKg-p.MeasuredKg9 : 0) : kg;
			double dCm = measured ? (p.MeasuredCm9>0 ? p.HeightCm-p.MeasuredCm9 : 0) : cm;
			double residual = p.Profile31==null ? 1.0 : .30;
			Strength = Measurements.Bound(residual*(0.14*dKg + 0.035*dCm) + 0.86*muscle, -4.5, 5.0);
			Skating = Measurements.Bound(-0.034*residual*dKg + 0.31*muscle - 0.83*fat, -6.0, 2.0);
			Acceleration = Measurements.Bound(-0.0022*residual*dKg + 0.009*muscle - 0.013*fat, -0.13, 0.07);
			Reach = goalie ? 0.0 : Measurements.Bound(0.004*cm, -0.07, 0.07);
			Load = 1.0 + Measurements.Bound(0.0012*kg - 0.006*muscle + 0.023*fat, -0.04, 0.17);
			Coverage = goalie ? Measurements.Bound(0.13*residual*cm, -1.5, 1.8) : 0.0;
		}

		internal double Weighted(int[] weights)
		{
			return (Skating * (double)weights[0] + Strength * (double)weights[5] + Coverage * (double)weights[4]) / (double)weights.Sum();
		}
	}
}
