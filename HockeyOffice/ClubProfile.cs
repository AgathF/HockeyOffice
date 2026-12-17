using System;
using System.Linq;

namespace HockeyOffice
{
	internal sealed class ClubProfile
	{
		internal readonly string ArenaInfo;

		internal readonly string Source;

		internal readonly int Rights;

		internal readonly int Owner;

		internal readonly int Public;

		internal readonly int Rent;

		internal readonly int Share;

		internal readonly int Target;

		internal readonly int Media;

		internal readonly int Air;

		internal static readonly string[] RightsNames = new string[4] { "Управление через концессию", "Долгосрочное партнёрство", "Региональное соглашение", "Матчевая аренда" };

		internal static readonly ClubProfile[] All = LeagueData.ReadRows("ClubProfiles.csv").Concat(Registry7.Extra("profile")).Select((string[] r, int i) => new ClubProfile(r, i)).ToArray();

		private ClubProfile(string[] r, int i)
		{
			if (int.Parse(r[0]) != i)
			{
				throw new FormatException("ClubProfiles.csv");
			}
			ArenaInfo = r[1];
			Source = r[2];
			Rights = int.Parse(r[3]);
			Owner = int.Parse(r[4]);
			Public = int.Parse(r[5]);
			Rent = int.Parse(r[6]);
			Share = int.Parse(r[7]);
			Target = int.Parse(r[8]);
			Media = int.Parse(r[9]);
			Air = int.Parse(r[10]);
		}
	}
}
