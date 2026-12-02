using System;

namespace MeepleZone.Domaines.Compte.Contrats.Modeles;

/// <summary>Retire une connexion externe du compte courant; <paramref name="ConnexionId"/> est le <c>Id</c> d'un <see cref="ConnexionDto"/>.</summary>
public sealed record RetirerConnexionRequete(Guid ConnexionId);
