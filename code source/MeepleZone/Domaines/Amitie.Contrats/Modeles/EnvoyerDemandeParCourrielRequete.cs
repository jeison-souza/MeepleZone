namespace MeepleZone.Domaines.Amitie.Contrats.Modeles;

/// <param name="Courriel">Courriel de la personne visée.</param>
/// <param name="Inviter">
/// Envoyer une invitation si aucun compte n'a vérifié ce courriel. La réponse est la même dans les deux cas.
/// </param>
public sealed record EnvoyerDemandeParCourrielRequete(string Courriel, bool Inviter = false);
