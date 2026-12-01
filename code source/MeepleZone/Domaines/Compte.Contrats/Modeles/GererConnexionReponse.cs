using MeepleZone.Domaines.Compte.Contrats.Enums;

namespace MeepleZone.Domaines.Compte.Contrats.Modeles;

/// <param name="CompteCree">Vrai seulement quand cette connexion vient de créer le compte.</param>
public sealed record GererConnexionReponse(
    StatutConnexion Statut,
    UtilisateurConnecteDto? Utilisateur,
    bool CompteCree = false
);
