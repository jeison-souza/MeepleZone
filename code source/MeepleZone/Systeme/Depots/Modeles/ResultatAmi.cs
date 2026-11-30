using System;

namespace MeepleZone.Systeme.Depots.Modeles;

public sealed record ResultatAmi(Guid UtilisateurId, string NomAffichage, DateTimeOffset AmisDepuis, string VisibiliteCollection, Guid? PhotoId);
