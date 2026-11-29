using System;
using System.Collections.Generic;

namespace MeepleZone.Systeme.Depots.Modeles;

/// <summary>
/// Identifiants des demandes à rattacher au compte qui vérifie son courriel, et de celles à supprimer.
/// </summary>
public sealed record DecisionRattachement(IReadOnlyList<Guid> ARattacher, IReadOnlyList<Guid> ASupprimer);
