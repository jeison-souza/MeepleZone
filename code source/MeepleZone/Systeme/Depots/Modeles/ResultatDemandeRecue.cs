using System;

namespace MeepleZone.Systeme.Depots.Modeles;

public sealed record ResultatDemandeRecue(Guid Id, string NomDemandeur, DateTimeOffset CreeLe, Guid? PhotoId);
