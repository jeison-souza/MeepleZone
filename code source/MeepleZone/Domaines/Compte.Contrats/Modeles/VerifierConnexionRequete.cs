using System;

namespace MeepleZone.Domaines.Compte.Contrats.Modeles;

/// <summary>
/// Demande si le compte choisi chez le fournisseur est celui d'une connexion de la personne connectée.
/// </summary>
public sealed record VerifierConnexionRequete(
    Guid ConnexionId,
    string Fournisseur,
    string IdentifiantCompteExterne
);
