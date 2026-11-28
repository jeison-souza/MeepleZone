using System;

namespace MeepleZone.Systeme.Depots.Modeles;

public sealed record ActiviteVerification(DateTimeOffset? DerniereDemandeDuCompte, int NombreDuCompte, int NombreVersAdresse);
