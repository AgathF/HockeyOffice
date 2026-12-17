using System.Linq;

namespace HockeyOffice
{
	internal sealed class Arena
	{
		internal readonly string City;

		internal readonly string Name;

		internal readonly int Seats;

		internal readonly int Zone;

		internal readonly int Ticket;

		internal readonly int Condition;

		internal readonly int LandPrice;

		internal readonly double Demand;

		internal static readonly Arena[] All = (from r in LeagueData.ReadRows("Arenas.csv").Concat(Registry7.Extra("arena"))
			orderby int.Parse(r[0])
			select new Arena(r)).ToArray();

		private Arena(string[] row)
		{
			City = row[1];
			Name = row[2];
			Seats = int.Parse(row[3]);
			Zone = int.Parse(row[4]);
			Ticket = int.Parse(row[5]);
			Demand = LeagueData.Number(row[6]);
			Condition = int.Parse(row[7]);
			LandPrice = int.Parse(row[8]);
		}
	}
}
