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
			double num = p.HeightCm - Measurements.Height(p);
			double num2 = p.BaseWeightKg - Measurements.Weight(p);
			double muscleChangeKg = p.MuscleChangeKg;
			double fatChangeKg = p.FatChangeKg;
			bool flag = p.Position == "Вратарь";
			Strength = Measurements.Bound(0.14 * num2 + 0.035 * num + 0.86 * muscleChangeKg, -4.5, 5.0);
			Skating = Measurements.Bound(-0.034 * num2 + 0.31 * muscleChangeKg - 0.83 * fatChangeKg, -6.0, 2.0);
			Reach = (flag ? 0.0 : Measurements.Bound(0.004 * num, -0.07, 0.07));
			Acceleration = Measurements.Bound(-0.0022 * num2 + 0.009 * muscleChangeKg - 0.013 * fatChangeKg, -0.13, 0.07);
			Load = 1.0 + Measurements.Bound(0.0012 * num2 - 0.006 * muscleChangeKg + 0.023 * fatChangeKg, -0.04, 0.17);
			Coverage = (flag ? Measurements.Bound(0.13 * num, -1.5, 1.8) : 0.0);
		}

		internal double Weighted(int[] weights)
		{
			return (Skating * (double)weights[0] + Strength * (double)weights[5] + Coverage * (double)weights[4]) / (double)weights.Sum();
		}
	}
}
