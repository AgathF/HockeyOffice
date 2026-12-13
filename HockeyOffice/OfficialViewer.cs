using System;
using System.Threading.Tasks;

namespace HockeyOffice
{
	internal delegate Task<PeriodGame> OfficialViewer(Func<string, PeriodGame> lineup);
}
