namespace RD.Corporation
{
	public sealed class ProjectForecast
	{
		internal ProjectForecast(int upfrontCost, int workUnits, int estimatedWeeks, ProjectNeeds missing)
		{
			UpfrontCost = upfrontCost;
			WorkUnits = workUnits;
			EstimatedWeeks = estimatedWeeks;
			Missing = missing;
		}

		public int UpfrontCost { get; }
		public int WorkUnits { get; }
		// Zero when nobody can do one of the work packages.
		public int EstimatedWeeks { get; }
		public ProjectNeeds Missing { get; }
	}
}
