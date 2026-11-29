using System;

namespace MeepleZone.Systeme.Depots.Modeles;

public sealed record DemandeVerificationLue(Guid Id, Guid UtilisateurId, string Courriel, DateTimeOffset CreeLe, TimeSpan DureeValidite);
