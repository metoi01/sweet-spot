using System.Runtime.CompilerServices;

// Çekirdeğin internal üyeleri (ör. GameSession.GrantMoves, GoalTracker'ın değiştiren üyeleri) yalnız bu derlemelere açıktır.
// Saf System.Runtime.CompilerServices: motor derlemesine bağ yoktur (noEngineReferences korunur).
// Derleme adı "SweetSpot.Sim.Editor"dır (ad alanı SweetSpot.SimEditor ayrı bir kavramdır; o adda derleme yoktur).
[assembly: InternalsVisibleTo("SweetSpot.Sim")]
[assembly: InternalsVisibleTo("SweetSpot.Sim.Editor")]
[assembly: InternalsVisibleTo("SweetSpot.Core.Tests")]
[assembly: InternalsVisibleTo("SweetSpot.Sim.Tests")]
[assembly: InternalsVisibleTo("SweetSpot.Cohort.Tests")]
[assembly: InternalsVisibleTo("SweetSpot.Levels.Tests")]
[assembly: InternalsVisibleTo("SweetSpot.View.Tests")]
