using System;
using System.Collections.Generic;

namespace MeepleZone.Systeme.Depots.Modeles;

/// <summary>
/// Ce qu'il faut savoir pour traiter les demandes d'amitié faites à un courriel au moment de sa vérification.
/// </summary>
/// <param name="UtilisateurId">La personne qui vérifie son courriel.</param>
/// <param name="Demandes">Demandes faites à ce courriel et rattachées à aucun compte.</param>
/// <param name="DemandeursDejaRattaches">Personnes qui ont déjà une demande rattachée à son compte.</param>
/// <param name="Amis">Ses amis.</param>
public sealed record ContexteRattachement(
    Guid UtilisateurId,
    IReadOnlyList<DemandeNonRattachee> Demandes,
    IReadOnlyCollection<Guid> DemandeursDejaRattaches,
    IReadOnlyCollection<Guid> Amis
);
